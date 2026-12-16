using Npgsql;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
namespace OPCUA_PROJECT
{
    /// <summary>
    /// Construit un cache en mémoire (plc_id + NodeId -> infos variable)
    /// à partir de monitored_variables, pour que PostgresService puisse
    /// retrouver rapidement le variable_id (+ plc_id, + si c'est un
    /// indicateur de défaut) de chaque mesure reçue, sans requête DB
    /// supplémentaire à chaque écriture.
    ///
    /// Ce service ne fait que LIRE — monitored_variables est la source de
    /// vérité, remplie via l'Admin Panel/API.
    ///
    /// Correctifs :
    ///  C2 : le cache n'est plus vidé puis rempli en place pendant que les
    ///       notifications le lisent. On construit un NOUVEAU dictionnaire
    ///       puis on échange la référence d'un coup (les lecteurs voient
    ///       toujours un cache complet). Si la DB échoue en cours de
    ///       construction, l'ancien cache reste en place.
    ///  C5 : la clé est (PlcId, NodeId) et non plus (PlcName, NodeId) :
    ///       renommer un PLC ne casse plus l'écriture des mesures.
    /// </summary>
    public class MonitoredVariablesService
    {
        private readonly string _connectionString;
        public readonly struct VariableInfo
        {
            public int VariableId { get; init; }
            public int PlcId { get; init; }
            public bool IsFaultIndicator { get; init; }
        }
        // volatile : l'échange de référence est visible immédiatement par
        // tous les threads (notifications OPC-UA).
        private volatile Dictionary<(int PlcId, string NodeId), VariableInfo> _cache = new();
        public MonitoredVariablesService(string connectionString)
        {
        _connectionString = connectionString;
        }
        public async Task BuildCacheAsync(List<PlcDefinition> plcs, LogService? logger = null)
        {
            var fresh = new Dictionary<(int PlcId, string NodeId), VariableInfo>();
            if (plcs.Count > 0)
            {
                await using var conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();
                // Une seule requête pour tous les PLCs actifs (avant : une
                // requête par PLC à chaque cycle de 30 s).
                const string sql = @"
                    SELECT plc_id, id, node_id, is_fault_indicator
                    FROM monitored_variables
                    WHERE plc_id = ANY(@plcIds) AND enabled = true";
                await using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@plcIds", plcs.Select(p => p.Id).ToArray());
                await using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    var plcId = reader.GetInt32(0);
                    var variableId = reader.GetInt32(1);
                    var nodeId = reader.GetString(2);
                    var isFaultIndicator = reader.GetBoolean(3);
                    fresh[(plcId, nodeId)] = new VariableInfo
                    {
                        VariableId = variableId,
                        PlcId = plcId,
                        IsFaultIndicator = isFaultIndicator
                    };
                }
            }
            // Échange atomique : jamais de cache "à moitié vide".
            _cache = fresh;
            if (logger != null)
                await logger.InfoAsync($"[MonitoredVariablesService] Cache construit : {fresh.Count} variable(s).");
        }
        public bool TryGetVariableInfo(int plcId, string nodeId, out VariableInfo info)
        {
            // Une seule lecture de la référence : on travaille sur un
            // instantané cohérent même si un échange a lieu entre-temps.
            var snapshot = _cache;
            return snapshot.TryGetValue((plcId, nodeId), out info);
        }
    }
}
