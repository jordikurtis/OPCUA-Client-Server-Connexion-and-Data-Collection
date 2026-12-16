using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

using Opc.Ua;
using Opc.Ua.Client;
using Opc.Ua.Configuration;


namespace OPCUA_PROJECT
{
    public class OPCUAService : IOpcUaClient, IDisposable //  IDiposable est tout en bas !! 
    {
        //logger 
        private readonly LogService _logger;
        public OPCUAService(LogService logger)
        {
            _logger = logger;
        }


        /// Implémentation du client OPC UA.
        /// Gère connexion, session, subscription et monitoring pour UN PLC.
        /// Appelée en parallèle pour chaque PLC.
        private Session? _session;
        private Subscription? _subscription;
        private bool _disposed;

        private ConfiguredEndpoint? _endpoint;
        private ApplicationConfiguration? _appConfig;


        //  Watchdog 
        // Stockés pour pouvoir recréer la session + subscription
        // lors d'une reconnexion automatique
        private PlcDefinition? _plc;
        private Func<MeasurementsData, Task>? _onDataReceived;
        private PlcStatus _currentStatus = PlcStatus.Offline;
        // Stocké pour que la reconnexion (watchdog) puisse aussi
        // observer l'annulation demandée par PlcConnectionManager — sans
        // ça, une reconnexion en cours pourrait recréer une session juste
        // après que DisconnectAsync l'ait proprement fermée.
        private CancellationToken _cancellationToken;
        // SemaphoreSlim : garantit qu'UNE SEULE tentative de connexion
        // (initiale OU reconnexion) tourne à la fois.
        private readonly SemaphoreSlim _reconnectLock = new SemaphoreSlim(1, 1);
        // Délai initial entre tentatives (doublé à chaque échec)
        private const int InitialRetryDelaySeconds = 5;
        private const int MaxRetryDelaySeconds = 60;
        // Interface 
        // (équivalent de : get { return _session?.Connected ?? false; })
        public bool IsConnected => _session?.Connected ?? false;


        // ── Statuts possibles du PLC ─────────────────────────
        public enum PlcStatus
        {
        Online,        //  connecté, données reçues
        Offline,       //  connexion perdue
        Reconnecting   //  tentative de reconnexion en cours
        }
        // CONNEXION PRINCIPALE
        //
        // C3 : la connexion initiale est maintenant retentée avec le même
        // délai croissant que la reconnexion (5s -> 10s -> 20s -> 60s max).
        // Avant, un PLC injoignable au démarrage faisait planter cette
        // tâche une fois pour toutes (jamais retenté tant que la config
        // ne changeait pas).
        public async Task ConnectAndMonitorAsync(
            PlcDefinition plc,
            Func<MeasurementsData, Task> onDataReceived,
            CancellationToken cancellationToken)
        {
            // Stockage pour la reconnexion automatique
            _plc = plc;
            _onDataReceived = onDataReceived;
            _cancellationToken = cancellationToken;
            Console.WriteLine($"\n[{plc.Name}] Connexion à {plc.EndpointUrl}...");
            try
            {
                // Même verrou que la reconnexion : un KeepAlive négatif
                // pendant la connexion initiale ne peut pas lancer une
                // seconde tentative en parallèle.
                await _reconnectLock.WaitAsync(cancellationToken);
            try
            {
                    if (!await ConnectWithRetryAsync(delayFirst: false))
                     return; // annulé pendant les tentatives
            }
                finally
                {
                _reconnectLock.Release();
                 }
            // Garder la tâche active jusqu'à annulation (arrêt individuel
            // de ce PLC demandé par PlcConnectionManager).
            await Task.Delay(Timeout.Infinite, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                Log($"[{_plc?.Name}] Arrêt demandé — fin du monitoring.");
            }
            finally
            {
                // Aucune session ne doit survivre à l'arrêt, même si
                // l'annulation est arrivée en plein milieu d'une tentative.
                await CleanupSessionAsync();
            }
        }



        // ÉTABLISSEMENT COMPLET : config + endpoint + session + subscription
        // Appelée pour la connexion initiale ET chaque reconnexion.
        // Tout ou rien : si une étape échoue, l'appelant nettoie.
        private async Task EstablishAsync()
        {
            // Repartir d'un état propre (ancienne session éventuelle)
            await CleanupSessionAsync();
            // Config OPC-UA (construite une seule fois)
            _appConfig ??= await BuildConfigAsync();
            // Endpoint (sélectionné une seule fois, réutilisé ensuite).
            // Fait ici, et plus dans ConnectAndMonitorAsync, pour que la

            // sélection soit AUSSI retentée si le PLC est hors ligne.
            if (_endpoint == null)
            {
            var endpointDesc = CoreClientUtils.SelectEndpoint(_appConfig, _plc!.EndpointUrl, useSecurity: false);
            var endpointConfig = EndpointConfiguration.Create(_appConfig);
            _endpoint = new ConfiguredEndpoint(null, endpointDesc, endpointConfig);
            }
            await CreateSessionAsync();
            await CreateSubscriptionAsync();
        }
        // BOUCLE DE (RE)CONNEXION
        // Délai croissant (5s -> 10s -> 20s -> 40s -> max 60s).
        // delayFirst = true  : reconnexion (on attend avant le 1er essai)
        // delayFirst = false : connexion initiale (1er essai immédiat)
        // Renvoie true si connecté, false si annulé.
        //
        // C4 : la réussite est un résultat EXPLICITE de EstablishAsync.
        // Avant, la boucle testait IsConnected : une session recréée mais
        // une souscription ratée (ou une session pas encore marquée
        // déconnectée) faisait sortir la boucle sans souscription active.
        private async Task<bool> ConnectWithRetryAsync(bool delayFirst)
        {
            int delaySeconds = InitialRetryDelaySeconds;
            int attempt = 0;
            bool first = true;
            while (!_cancellationToken.IsCancellationRequested)
            {
                if (!(first && !delayFirst))
                {
                    Log($"[WATCHDOG] Nouvelle tentative dans {delaySeconds}s... ", LogService.LogLevel.INFO);
                    try
                    {
                        await Task.Delay(TimeSpan.FromSeconds(delaySeconds), _cancellationToken);
                    }
                    catch (OperationCanceledException)
                    {
                        Log("[WATCHDOG] Arrêt demandé pendant l'attente — abandon.");
                        return false;
                    }
                    // Délai croissant — plafonné à MaxRetryDelaySeconds
                    delaySeconds = Math.Min(delaySeconds * 2, MaxRetryDelaySeconds);
                }
                first = false;
                attempt++;
                try
                {
                    await EstablishAsync();
                SetStatus(PlcStatus.Online);
                Log($"[WATCHDOG]  Connexion établie (tentative {attempt}).", LogService.LogLevel.INFO);
                return true;
                }
                catch (Exception ex)
                {
                    Log($"[WATCHDOG]  Tentative {attempt} échouée : {ex.Message}", LogService.LogLevel.ERROR);
                    // Jamais de session sans souscription : on referme tout
                    // avant la tentative suivante.
                    await CleanupSessionAsync();
                }
            }
            return false;
        }



        // CRÉATION DE LA SESSION
        // Appelée à chaque (re)connexion
        private async Task CreateSessionAsync()
        {
            _session = await Session.Create(
                _appConfig!,
                _endpoint!,
                true,
                $"Session_{_plc!.Name}",
                60000,
                new UserIdentity(new AnonymousIdentityToken()),
                null);

            //  Watchdog : brancher KeepAlive sur la nouvelle session ──
            _session.KeepAlive += OnKeepAlive;
            Log($"[SESSION]  Connecté — ID: {_session.SessionId}");
        }


        // CRÉATION DE LA SUBSCRIPTION + MONITORED ITEMS
        // Appelée à chaque (re)connexion
        private async Task CreateSubscriptionAsync()
        {
            _subscription = new Subscription(_session!.DefaultSubscription)
            {
                PublishingInterval = 3000,
                PublishingEnabled = true,
                Priority = 0
            };
            _session!.AddSubscription(_subscription);
            _subscription.Create();

            Log($"[SUBSCRIPTION] Créée pour {_plc!.Name}");

            foreach (var node in _plc!.Nodes)
            {
                foreach (var variable in node.Variables.Where(v => v.Enabled))
                {
                    var item = new MonitoredItem(_subscription.DefaultItem)
                    {
                        StartNodeId = NodeId.Parse(variable.NodeId),
                        AttributeId = Attributes.Value,
                        SamplingInterval = 0, // mettre 0 veux dire - Aussi vite que possible , le serveur notifie a chaque changement de valeur , on recois et met dans DB
                        QueueSize = 10,
                        DiscardOldest = true,
                        DisplayName = $"{_plc.Name}.{node.Name}.{variable.Name}"
                    };


                    // Capture du contexte pour le handler
                    var plcId = _plc.Id;          // C5 : identifiant stable du PLC
                    var plcName = _plc.Name;
                    var nodeName = node.Name;
                    var variableName = variable.Name;
                    var nodeId = variable.NodeId;
                    item.Notification += (mi, e) =>
                    {
                        foreach (var value in mi.DequeueValues())
                        {
                            var data = new MeasurementsData
                            {
                                PlcId = plcId,
                                PlcName = plcName,
                                NodeName = nodeName,
                                VariableName = variableName,
                                NodeId = nodeId,
                                Value = value.Value,
                                Status = value.StatusCode.ToString(),
                                SourceTimestamp = value.SourceTimestamp
                            };
                            Console.WriteLine(data);
                            _ = _onDataReceived!(data);
                        }
                    };
                    _subscription.AddItem(item);
                    Log($"[MONITORING] Actif : {node.Name}.{variable.Name}");
                }
            }
            _subscription.ApplyChanges();
            await Task.CompletedTask;
        }


        // WATCHDOG — KeepAlive Handler
        // Déclenché automatiquement par la librairie OPC-UA
        // à intervalle régulier pour vérifier la connexion
        private void OnKeepAlive(ISession session, KeepAliveEventArgs e)
        {
            if (ServiceResult.IsBad(e.Status))
            {
                if (_cancellationToken.IsCancellationRequested)
                {
                    // Arrêt déjà demandé par PlcConnectionManager — pas la
                    // peine de tenter une reconnexion sur un PLC qu'on est
                    // en train d'arrêter volontairement.
                    return;
                }

                // Connexion perdue - déclencher reconnexion
                Log($"[WATCHDOG] KeepAlive échoué — Status: {e.Status}", LogService.LogLevel.ERROR);
                SetStatus(PlcStatus.Offline);
                // Fire-and-forget : ne bloque pas le thread KeepAlive
                _ = TriggerReconnectAsync();
            }
            // Si statut OK - rien à faire, connexion active
        }


        // RECONNEXION AUTOMATIQUE (après perte de connexion)
        private async Task TriggerReconnectAsync()
        {
            // Si une connexion/reconnexion est déjà en cours → on sort
            // WaitAsync(0) = essai non bloquant
            if (!await _reconnectLock.WaitAsync(0))
            {
                Log("[WATCHDOG] Reconnexion déjà en cours — ignoré.");
                return;
            }
            try
            {
                if (_cancellationToken.IsCancellationRequested)
                return;
            SetStatus(PlcStatus.Reconnecting);
            await ConnectWithRetryAsync(delayFirst: true);
            }
            catch (Exception ex)
            {
                Log($"[WATCHDOG] Erreur inattendue pendant la reconnexion : {ex.Message}", LogService.LogLevel.ERROR);
            }
            finally
            {
                // Toujours libérer le verrou — même en cas d'exception
                _reconnectLock.Release();
            }
        }
        // NETTOYAGE — Ferme proprement subscription + session
        // Appelé avant chaque tentative et à l'arrêt.
        // Chaque étape a son propre try/catch : avant, l'échec de la
        // suppression de la souscription empêchait de fermer la session,
        // qui restait ouverte (et son KeepAlive branché).
        private async Task CleanupSessionAsync()
        {
            var subscription = _subscription;
            var session = _session;
            _subscription = null;
            _session = null;
            if (subscription != null)
            {
            try { await subscription.DeleteAsync(true, CancellationToken.None); }
            catch { /* souscription peut-être déjà morte */ }
            }
            if (session != null)
            {
                // Débrancher le KeepAlive avant de fermer
                try { 
                    session.KeepAlive -= OnKeepAlive; 
                
                } 

                catch { 

                }

                try {
                    await session.CloseAsync(); 
                } 
                catch { 
                    /* session peut-être déjà morte */ 
                }
                try { 
                    session.Dispose(); 
                } 
                catch 
                { 

                }
            }
        }
        // DÉCONNEXION MANUELLE
        public async Task DisconnectAsync()
        {
            Log($"[{_plc?.Name}] Déconnexion...");
            await CleanupSessionAsync();
            SetStatus(PlcStatus.Offline);
            Console.WriteLine(" Déconnecté.");
        }
        // STATUT + LOGGING
        private void SetStatus(PlcStatus status)
        {
            _currentStatus = status;
            var emoji = status switch
            {
                PlcStatus.Online => "OK",
                PlcStatus.Offline => "STOP",
                PlcStatus.Reconnecting => "PAUSE",
                _ => "STAND-BY"
            };
            Log($"[STATUS] {emoji} {_plc?.Name} — {status.ToString().ToUpper()}");
        }
        private void Log(string message, LogService.LogLevel level = LogService.LogLevel.INFO)
        {
            _ = _logger.LogAsync(level, message, _plc?.Name ?? "SYSTEM");
        }
        // CONFIGURATION OPC-UA
        private static async Task<ApplicationConfiguration> BuildConfigAsync()
        {
            const string certStore =
                @"%CommonApplicationData%\OPC Foundation\CertificateStores";
            var config = new ApplicationConfiguration
            {
                ApplicationName = "OPC UA - TENNECO",
                ApplicationUri = Utils.Format(
                                    @"urn:{0}:OPC UA - JORDI-TENNECO",
                                    System.Net.Dns.GetHostName()),
                ApplicationType = ApplicationType.Client,
                ClientConfiguration = new ClientConfiguration
                {
                    DefaultSessionTimeout = 60000
                },
                TransportQuotas = new TransportQuotas
                {
                    OperationTimeout = 60000,
                    MaxStringLength = 1048576,
                    MaxByteStringLength = 1048576,
                    MaxArrayLength = 65535,
                    MaxMessageSize = 4194304,
                },
                SecurityConfiguration = new SecurityConfiguration
                {
                    ApplicationCertificate = new CertificateIdentifier
                    {
                        StoreType = "Directory",
                        StorePath = $"{certStore}\\MachineDefault",
                        SubjectName = "OPC UA - JORDI-TENNECO"
                    },
                    TrustedPeerCertificates = new CertificateTrustList
                    {
                        StoreType = "Directory",
                        StorePath = $"{certStore}\\UA Applications"
                    },
                    TrustedIssuerCertificates = new CertificateTrustList
                    {
                        StoreType = "Directory",
                        StorePath = $"{certStore}\\UA Certificate Authorities"
                    },
                    RejectedCertificateStore = new CertificateTrustList
                    {
                        StoreType = "Directory",
                        StorePath = $"{certStore}\\RejectedCertificates"
                    },
                    AutoAcceptUntrustedCertificates = true,
                    AddAppCertToTrustedStore = true
                }
            };
            await config.ValidateAsync(ApplicationType.Client);
            config.CertificateValidator.CertificateValidation += (s, e) =>
            {
                e.Accept = true;
            };
            return config;
        }
        // IDISPOSABLE
        public void Dispose()
        {
            if (_disposed) return;
            _session?.Dispose();
            _subscription?.Dispose();
            _reconnectLock.Dispose();
            _disposed = true;
        }
    }
}





