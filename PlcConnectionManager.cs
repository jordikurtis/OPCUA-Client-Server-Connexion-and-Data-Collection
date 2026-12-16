using System;
using System.IO;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;


namespace OPCUA_PROJECT
{
    /// <summary>
    /// File d'attente d'écriture pour UN PLC (correctif C6).
    ///
    /// Problème d'avant : chaque notification OPC-UA lançait son propre
    /// SaveAsync en parallèle (fire-and-forget) :
    ///   - aucun ordre garanti entre deux valeurs successives,
    ///   - aucune mise en attente si la DB tombait (mesures perdues).
    ///
    /// Maintenant : les notifications ne font qu'ajouter la mesure dans un
    /// Channel (instantané, ne bloque jamais le thread OPC-UA) et UN SEUL
    /// consommateur par PLC les écrit dans l'ordre d'arrivée. Si la DB est
    /// indisponible, la mesure en cours est réessayée (délai croissant,
    /// max 30 s) et les suivantes attendent en mémoire.
    ///
    /// Contrat de la fonction d'écriture (save) :
    ///   true  = traitée (écrite, ou abandonnée car irrécupérable) -> suivante
    ///   false = panne temporaire de la DB -> on réessaie la même mesure
    /// </summary>
    public sealed class PlcWriteQueue : IAsyncDisposable
    {
        // Au-delà, les mesures LES PLUS ANCIENNES sont abandonnées (et
        // comptées dans le log) pour ne jamais saturer la mémoire.
        // 60 000 mesures ~ 12 Mo par PLC.
        private const int Capacity = 60_000;

        // Temps laissé à la file pour se vider à l'arrêt d'un PLC.
        private static readonly TimeSpan FlushTimeout = TimeSpan.FromSeconds(5);
        private const double MaxRetryDelaySeconds = 30;
        private readonly string _plcName;
        private readonly Func<MeasurementsData, Task<bool>> _save;
        private readonly LogService _logger;
        private readonly Channel<MeasurementsData> _channel;
        private readonly CancellationTokenSource _abort = new();
        private readonly Task _consumer;
        private long _dropped;
        public PlcWriteQueue(string plcName,Func<MeasurementsData, Task<bool>> save,LogService logger)
        {
        _plcName = plcName;
            _save = save;
            _logger = logger;


            _channel = Channel.CreateBounded<MeasurementsData>(new BoundedChannelOptions(Capacity)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
                    SingleReader = true,
                    SingleWriter = false
                },
                OnDropped);
            _consumer = Task.Run(ConsumeAsync);
        }
        /// <summary>
        /// À passer à OPCUAService comme callback onDataReceived.
        /// Instantané : ne fait qu'ajouter la mesure dans la file.
        /// </summary>
        public Task Enqueue(MeasurementsData data)
        {
            _channel.Writer.TryWrite(data);
            return Task.CompletedTask;
        }
        private void OnDropped(MeasurementsData droppedItem)
        {
            var n = Interlocked.Increment(ref _dropped);
            if (n == 1 || n % 1000 == 0)
            {
                _ = _logger.LogAsync(LogService.LogLevel.WARNING, $"File d'écriture pleine : {n} mesure(s) la/les plus ancienne(s) abandonnée(s).", _plcName);
            }
        }
        private async Task ConsumeAsync()
        {
            var token = _abort.Token;
            var reader = _channel.Reader;
            try
            {
                // WaitToReadAsync renvoie false quand la file est complétée
                // ET vide -> le consommateur se termine proprement.
                while (await reader.WaitToReadAsync(token))
                {
                    while (reader.TryRead(out var data))
                    {
                        await SaveWithRetryAsync(data, token);
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // Abandon forcé (DB toujours indisponible à l'arrêt).
            }
        }
        private async Task SaveWithRetryAsync(MeasurementsData data, CancellationToken token)
        {
            var delay = TimeSpan.FromSeconds(1);
            var warned = false;
            while (true)
            {
                bool done;
                try
                {
                    done = await _save(data);
                }
                catch (Exception ex)
                {
                    // Erreur inattendue : on abandonne CETTE mesure plutôt
                    // que de bloquer toute la file derrière elle.
                    await _logger.LogAsync(
                        LogService.LogLevel.ERROR,
                        $"Mesure abandonnée (erreur inattendue) : {ex.Message}",
                        _plcName);
                    return;
                }
                if (done)
                {
                    if (warned)
                    {
                        await _logger.LogAsync(
                            LogService.LogLevel.INFO,
                            "DB de nouveau disponible — reprise des écritures.",
                            _plcName);
                    }
                    return;
                }
                if (!warned)
                {
                    warned = true;
                    await _logger.LogAsync(
                        LogService.LogLevel.WARNING,
                        "DB indisponible — les mesures sont mises en attente en mémoire.",
                        _plcName);
                }
                await Task.Delay(delay, token);
                delay = TimeSpan.FromSeconds(Math.Min(delay.TotalSeconds * 2, MaxRetryDelaySeconds));
            }
        }
        /// <summary>
        /// Arrêt : on ferme l'entrée, on laisse FlushTimeout à la file pour
        /// se vider, puis on abandonne ce qui reste (DB toujours en panne).
        /// À appeler APRÈS la fin de la tâche de monitoring du PLC.
        /// </summary>
        public async ValueTask DisposeAsync()
        {
            _channel.Writer.TryComplete();
            var finished = await Task.WhenAny(_consumer, Task.Delay(FlushTimeout));
            if (finished != _consumer)
            {
            var left = _channel.Reader.Count;
            _abort.Cancel();
            await _logger.LogAsync(
                LogService.LogLevel.WARNING,
                $"Arrêt avec DB indisponible : {left} mesure(s) non écrite(s).",
                _plcName);
            try { await _consumer; } catch { /* déjà journalisé */ }
            }
            _abort.Dispose();
        }
    }
}
