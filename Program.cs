using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using OPCUA_PROJECT;

namespace OPCUA_PROJECT
{
    class Program
    {
        private const string ConnectionString =
            "Host=localhost;Port=5432;Database=OPC_UA Data;" +
            "Username=postgres;Password=Julie alisson";

        static async Task Main()
        {
            Console.WriteLine("=== OPC UA Client — Tenneco Kolben Ring ===\n");

            var logger = new LogService("logs");
            await logger.InfoAsync("OPCUA Client démarré !!! ");

            using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using OPCUA_PROJECT;

namespace OPCUA_PROJECT
{
    class Program
    {
        private const string ConnectionString =
            "Host=localhost;Port=5432;Database=OPC_UA Data;" +
            "Username=postgres;Password=Julie alisson";
         /*
         * Changements de comportement voulus :
         - plus de "return" si aucun PLC actif au démarrage : le collecteur attend
          et démarre les PLCs ajoutés plus tard (rechargement toutes les 30 s) ;
         - DB indisponible au démarrage : attente (10 s) au lieu de quitter.
         */
        static async Task Main()
        {
            Console.WriteLine("=== OPC UA Client — Tenneco Kolben Ring ===\n");

            var logger = new LogService("Les Erreurs - logs");
            await logger.InfoAsync("OPCUA Client démarré !!! ");


            using var shutdownCts = new CancellationTokenSource();
            Console.CancelKeyPress += (_, e) =>
            {
                e.Cancel = true;
                Console.WriteLine("\nArrêt demandé (Ctrl+C) — fermeture propre des connexions...");
                shutdownCts.Cancel();
            };

            var configService = new PostgresConfigService(ConnectionString);
            var variablesService = new MonitoredVariablesService(ConnectionString);
            var faultEventService = new FaultEventService(ConnectionString, logger);
            var db = new PostgresService(ConnectionString, variablesService, faultEventService, logger);

            // Attendre la DB au lieu de quitter : au redémarrage du serveur,
            // le collecteur peut démarrer avant PostgreSQL.
            while (!await db.TestConnectionAsync())
            {
                await logger.ErrorAsync("DB inaccessible — nouvelle tentative dans 10 s.");
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(10), shutdownCts.Token);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
            }

            // Le manager charge la config et construit le cache lui-même
            // dès son premier cycle (avant de démarrer les connexions).
            var manager = new PlcConnectionManager(
                configService,
                variablesService,
                db.TrySaveAsync,          // <- était : data => db.SaveAsync(data)
                logger,
                reloadInterval: TimeSpan.FromSeconds(30));

            Console.WriteLine("En cours d'exécution — Ctrl+C pour arrêter proprement.\n");
            await manager.RunAsync(shutdownCts.Token);

            Console.WriteLine("Arrêt terminé.");
        }
    }
}
