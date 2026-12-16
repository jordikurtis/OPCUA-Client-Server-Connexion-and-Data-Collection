using Npgsql;
using System;
using System.Threading.Tasks;
namespace OPCUA_PROJECT
{
    public class PostgresService : IDatabaseService
    {
        private readonly string _connectionString;
        private readonly MonitoredVariablesService _variables;
        private readonly FaultEventService _faultEvents;
        private readonly LogService? _logger;

        public PostgresService(
            string connectionString,
            MonitoredVariablesService variables,
            FaultEventService faultEvents,
            LogService? logger = null)
        {
        _connectionString = connectionString;
            _variables = variables;
            _faultEvents = faultEvents;
            _logger = logger;
        }
        /// <summary>
        /// Gardé pour respecter IDatabaseService. Le collecteur utilise
        /// TrySaveAsync (via PlcWriteQueue) pour pouvoir réessayer.
        /// </summary>
        public Task SaveAsync(MeasurementsData data) => TrySaveAsync(data);
        /// <summary>
        /// Écrit une mesure. Valeur de retour (contrat de PlcWriteQueue) :
        ///   true  = traitée : écrite, OU abandonnée car irrécupérable
        ///           (variable inconnue, erreur de donnée) -> mesure suivante
        ///   false = panne TEMPORAIRE de la DB (connexion, timeout...)
        ///           -> la file réessaiera la même mesure plus tard
        /// </summary>
        public async Task<bool> TrySaveAsync(MeasurementsData data)
        {
            // Lookup en mémoire : (PlcId, NodeId) -> VariableId + PlcId
            // + IsFaultIndicator (rempli par MonitoredVariablesService.BuildCacheAsync)
            if (!_variables.TryGetVariableInfo(data.PlcId, data.NodeId, out var info))
            {
                if (_logger != null)
                    await _logger.WarningAsync($"Variable inconnue en DB (NodeId = {data.NodeId}), écriture ignorée.", data.PlcName);
                else
                    Console.WriteLine($"DB: NodeId {data.NodeId} inconnu, écriture ignorée.");
                return true;
            }
            // Horodatage : absent (DateTime.MinValue) -> heure de réception ;
            // Kind non précisé -> considéré UTC (valeur OPC-UA).
            var ts = data.SourceTimestamp == default ? DateTime.UtcNow : data.SourceTimestamp;
            if (ts.Kind == DateTimeKind.Unspecified)
                ts = DateTime.SpecifyKind(ts, DateTimeKind.Utc);
            try
            {
                const string sql = @"INSERT INTO measurements (variable_id, value, status, source_timestamp)
                                      VALUES (@variableId, @value, @status, @ts);";
            await using var conn = new NpgsqlConnection(_connectionString);
            await conn.OpenAsync();
            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@variableId", info.VariableId);
            cmd.Parameters.AddWithValue("@value", data.Value?.ToString() ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@status", data.Status);
            cmd.Parameters.AddWithValue("@ts", ts);
            await cmd.ExecuteNonQueryAsync();
            }
            catch (Exception ex) when(IsTransient(ex))
            {
                Console.WriteLine($"DB indisponible (nouvel essai plus tard) : {ex.Message}");
                return false;
            }
            catch (Exception ex)
            {
                // Erreur propre à cette mesure (donnée invalide, contrainte...) :
                // réessayer ne servirait à rien et bloquerait la file.
                var msg = $"Mesure abandonnée ({data.NodeName}.{data.VariableName}) : {ex.Message}";
                if (_logger != null)
                    await _logger.LogAsync(LogService.LogLevel.ERROR, msg, data.PlcName);
                else
                    Console.WriteLine($"DB Erreur : {msg}");
                return true;
            }
            Console.WriteLine($"DB Ok -> {data}");
            // Fehlermeldung : measurements garde l'historique brut comme
            // pour toute variable ; en plus, si celle-ci est marquée
            // comme indicateur de défaut, on fait passer la valeur par
            // la détection de transition (ouverture/fermeture fault_events).
            // Bloc séparé : la mesure est déjà écrite, une erreur ici ne
            // doit surtout pas la faire réécrire (doublon).
            if (info.IsFaultIndicator)
            {
                try
                {
                    await _faultEvents.HandleValueAsync(
                        info.PlcId, info.VariableId, data.Value?.ToString(), data.SourceTimestamp);
                }
                catch (Exception ex)
                {
                    var msg = $"Erreur détection de défaut ({data.NodeName}.{data.VariableName}) : {ex.Message}";
                    if (_logger != null)
                        await _logger.LogAsync(LogService.LogLevel.ERROR, msg, data.PlcName);
                    else
                        Console.WriteLine($"DB Erreur : {msg}");
                }
            }
            return true;
        }
        /// <summary>
        /// Panne temporaire (réessayer a un sens) : connexion/IO/timeout,
        /// ou erreur PostgreSQL de classe 08 (connexion), 53 (ressources),
        /// 57 (arrêt/redémarrage du serveur), 40001/40P01 (sérialisation,
        /// deadlock).
        /// </summary>
        private static bool IsTransient(Exception ex) => ex switch
        {
            PostgresException pg =>
                (pg.SqlState ?? "").StartsWith("08") ||
                (pg.SqlState ?? "").StartsWith("53") ||
                (pg.SqlState ?? "").StartsWith("57") ||
                pg.SqlState == "40001" || pg.SqlState == "40P01",
            NpgsqlException => true,
            TimeoutException => true,
            System.IO.IOException => true,
            System.Net.Sockets.SocketException => true,
            _ => false
        };
        public async Task<bool> TestConnectionAsync()
        {
            try
            {
                await using var conn = new NpgsqlConnection(_connectionString);
            await conn.OpenAsync();
            Console.WriteLine("DB Connexion PostgreSQL OK");
            return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"DB Connexion impossible: {ex.Message}");
                return false;
            }
        }
    }
}
