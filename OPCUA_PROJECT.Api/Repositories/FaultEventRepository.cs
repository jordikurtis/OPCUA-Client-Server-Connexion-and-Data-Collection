using Dapper;
using Npgsql;
using OPCUA_PROJECT.Api.Models;
namespace OPCUA_PROJECT.Api.Repositories
{
    public class FaultEventRepository : IFaultEventRepository
    {
        private readonly string _connectionString;
        public FaultEventRepository(string connectionString)
        {
            _connectionString = connectionString;
        }
        // Status calculé une seule fois ici, en SQL — toutes les méthodes
        // (actives, historique, paginée) en héritent automatiquement,
        // plus besoin de le recalculer en C# (voir FaultEventService).
        private const string StatusCase = @"
            CASE
                WHEN fe.cleared_at IS NOT NULL THEN 'Erledigt'
                WHEN fe.in_progress_at IS NOT NULL THEN 'In Bearbeitung'
                WHEN fe.acknowledged_at IS NOT NULL THEN 'Quittiert'
                ELSE 'Offen'
            END";
        private string SelectBase => @"
            SELECT
                fe.id,
                fe.plc_id          AS PlcId,
                pc.name            AS PlcName,
                fe.variable_id     AS VariableId,
                mv.variable_name   AS VariableName,
                fe.fault_code      AS FaultCode,
                fe.severity        AS Severity,
                fe.occurred_at     AS OccurredAt,
                fe.acknowledged_at AS AcknowledgedAt,
                fe.in_progress_at  AS InProgressAt,
                fe.cleared_at      AS ClearedAt,
                fe.cleared_by      AS ClearedBy,
                u.username         AS ClearedByUsername,
                " + StatusCase + @" AS Status
            FROM fault_events fe
            JOIN plc_configs pc ON pc.id = fe.plc_id
            JOIN monitored_variables mv ON mv.id = fe.variable_id
            LEFT JOIN users u ON u.id = fe.cleared_by";
        public async Task<(IEnumerable<FaultEvent> Items, int TotalCount)> GetAllPagedAsync(
            int? plcId, string? status, int page, int pageSize)
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            // Le CASE est répété ici (pas de référence à l'alias Status
            // dans le WHERE — Postgres ne l'autorise pas hors ORDER BY/GROUP BY).
            var whereClause = @"
                WHERE (@plcId IS NULL OR fe.plc_id = @plcId)
                  AND (@status IS NULL OR (" + StatusCase + @") = @status)";
            var countSql = @"
                SELECT COUNT(*)
                FROM fault_events fe
                " + whereClause;
            var pageSql = SelectBase + whereClause + @"
                ORDER BY fe.occurred_at DESC
                OFFSET @offset LIMIT @pageSize";
            var offset = (page - 1) * pageSize;
            var parameters = new { plcId, status, offset, pageSize };


            var totalCount = await connection.ExecuteScalarAsync<int>(countSql, parameters);
            var items = await connection.QueryAsync<FaultEvent>(pageSql, parameters);
            return (items, totalCount);
        }
        public async Task<IEnumerable<FaultEvent>> GetAllActiveAsync()
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            var sql = SelectBase + @"
                WHERE fe.cleared_at IS NULL
                ORDER BY fe.occurred_at DESC";
            return await connection.QueryAsync<FaultEvent>(sql);
        }
        public async Task<IEnumerable<FaultEvent>> GetActiveByPlcIdAsync(int plcId)
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            var sql = SelectBase + @"
                WHERE fe.plc_id = @plcId AND fe.cleared_at IS NULL
                ORDER BY fe.occurred_at DESC";
            return await connection.QueryAsync<FaultEvent>(sql, new { plcId });
        }
        public async Task<IEnumerable<FaultEvent>> GetHistoryByPlcIdAsync(int plcId, DateTime from, DateTime to)
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            var sql = SelectBase + @"
                WHERE fe.plc_id = @plcId AND fe.occurred_at BETWEEN @from AND @to
                ORDER BY fe.occurred_at DESC";
            return await connection.QueryAsync<FaultEvent>(sql, new { plcId, from, to });
        }
        public async Task<bool> AcknowledgeAsync(int id)
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            const string sql = @"
                UPDATE fault_events
                SET acknowledged_at = now()
                WHERE id = @id AND acknowledged_at IS NULL";
            var rowsAffected = await connection.ExecuteAsync(sql, new { id });
            return rowsAffected > 0;
        }
        public async Task<bool> StartProgressAsync(int id)
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            const string sql = @"
                UPDATE fault_events
                SET in_progress_at = now()
                WHERE id = @id AND in_progress_at IS NULL AND cleared_at IS NULL";
            var rowsAffected = await connection.ExecuteAsync(sql, new { id });
            return rowsAffected > 0;
        }
        public async Task<bool> ResolveManuallyAsync(int id, int userId)
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            const string sql = @"
                UPDATE fault_events
                SET cleared_at = now(), cleared_by = @userId
                WHERE id = @id AND cleared_at IS NULL";
            var rowsAffected = await connection.ExecuteAsync(sql, new { id, userId });
            return rowsAffected > 0;
        }
    }
}




/*using Dapper;
using Npgsql;
using OPCUA_PROJECT.Api.Models;
namespace OPCUA_PROJECT.Api.Repositories
{
    public class FaultEventRepository : IFaultEventRepository
    {
        private readonly string _connectionString;
        public FaultEventRepository(string connectionString)
        {
            _connectionString = connectionString;
        }
        // LEFT JOIN users pour ClearedByUsername — cleared_by est NULL pour
        // toute résolution automatique, donc JOIN (pas LEFT JOIN) exclurait
        // ces lignes-là.
        private const string SelectBase = @"
            SELECT
                fe.id,
                fe.plc_id          AS PlcId,
                pc.name            AS PlcName,
                fe.variable_id     AS VariableId,
                mv.variable_name   AS VariableName,
                fe.fault_code      AS FaultCode,
                fe.severity        AS Severity,
                fe.occurred_at     AS OccurredAt,
                fe.acknowledged_at AS AcknowledgedAt,
                fe.in_progress_at  AS InProgressAt,
                fe.cleared_at      AS ClearedAt,
                fe.cleared_by      AS ClearedBy,
                u.username         AS ClearedByUsername
            FROM fault_events fe
            JOIN plc_configs pc ON pc.id = fe.plc_id
            JOIN monitored_variables mv ON mv.id = fe.variable_id
            LEFT JOIN users u ON u.id = fe.cleared_by";
        public async Task<IEnumerable<FaultEvent>> GetAllAsync(int? plcId)
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            var sql = SelectBase +
                (plcId.HasValue ? " WHERE fe.plc_id = @plcId" : "") +
                " ORDER BY fe.occurred_at DESC";
            return await connection.QueryAsync<FaultEvent>(sql, new { plcId });
        }
        public async Task<IEnumerable<FaultEvent>> GetAllActiveAsync()
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            var sql = SelectBase + @"
                WHERE fe.cleared_at IS NULL
                ORDER BY fe.occurred_at DESC";
            return await connection.QueryAsync<FaultEvent>(sql);
        }
        public async Task<IEnumerable<FaultEvent>> GetActiveByPlcIdAsync(int plcId)
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            var sql = SelectBase + @"
                WHERE fe.plc_id = @plcId AND fe.cleared_at IS NULL
                ORDER BY fe.occurred_at DESC";
            return await connection.QueryAsync<FaultEvent>(sql, new { plcId });
        }
        public async Task<IEnumerable<FaultEvent>> GetHistoryByPlcIdAsync(int plcId, DateTime from, DateTime to)
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            var sql = SelectBase + @"
                WHERE fe.plc_id = @plcId AND fe.occurred_at BETWEEN @from AND @to
                ORDER BY fe.occurred_at DESC";
            return await connection.QueryAsync<FaultEvent>(sql, new { plcId, from, to });
        }
        public async Task<bool> AcknowledgeAsync(int id)
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            const string sql = @"
                UPDATE fault_events
                SET acknowledged_at = now()
                WHERE id = @id AND acknowledged_at IS NULL";
            var rowsAffected = await connection.ExecuteAsync(sql, new { id });
            return rowsAffected > 0;
        }
        public async Task<bool> StartProgressAsync(int id)
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            const string sql = @"
                UPDATE fault_events
                SET in_progress_at = now()
                WHERE id = @id AND in_progress_at IS NULL AND cleared_at IS NULL";
            var rowsAffected = await connection.ExecuteAsync(sql, new { id });
            return rowsAffected > 0;
        }
        public async Task<bool> ResolveManuallyAsync(int id, int userId)
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            const string sql = @"
                UPDATE fault_events
                SET cleared_at = now(), cleared_by = @userId
                WHERE id = @id AND cleared_at IS NULL";
            var rowsAffected = await connection.ExecuteAsync(sql, new { id, userId });
            return rowsAffected > 0;
        }
    }
}



/*
using Dapper;
using Npgsql;
using OPCUA_PROJECT.Api.Models;

namespace OPCUA_PROJECT.Api.Repositories
{
    public class FaultEventRepository : IFaultEventRepository
    {
        private readonly string _connectionString;

        public FaultEventRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        private const string SelectBase = @"
            SELECT
                fe.id,
                fe.plc_id          AS PlcId,
                pc.name            AS PlcName,
                fe.variable_id     AS VariableId,
                mv.variable_name   AS VariableName,
                fe.fault_code      AS FaultCode,
                fe.severity        AS Severity,
                fe.occurred_at     AS OccurredAt,
                fe.cleared_at      AS ClearedAt,
                fe.acknowledged_at AS AcknowledgedAt
            FROM fault_events fe
            JOIN plc_configs pc ON pc.id = fe.plc_id
            JOIN monitored_variables mv ON mv.id = fe.variable_id";

        // Dashboard / vue globale (/plcs) — tous PLCs confondus.
        public async Task<IEnumerable<FaultEvent>> GetAllActiveAsync()
        {
            await using var connection = new NpgsqlConnection(_connectionString);

            var sql = SelectBase + @"
                WHERE fe.cleared_at IS NULL
                ORDER BY fe.occurred_at DESC";

            return await connection.QueryAsync<FaultEvent>(sql);
        }

        public async Task<IEnumerable<FaultEvent>> GetActiveByPlcIdAsync(int plcId)
        {
            await using var connection = new NpgsqlConnection(_connectionString);

            var sql = SelectBase + @"
                WHERE fe.plc_id = @plcId AND fe.cleared_at IS NULL
                ORDER BY fe.occurred_at DESC";

            return await connection.QueryAsync<FaultEvent>(sql, new { plcId });
        }

        public async Task<IEnumerable<FaultEvent>> GetHistoryByPlcIdAsync(int plcId, DateTime from, DateTime to)
        {
            await using var connection = new NpgsqlConnection(_connectionString);

            var sql = SelectBase + @"
                WHERE fe.plc_id = @plcId AND fe.occurred_at BETWEEN @from AND @to
                ORDER BY fe.occurred_at DESC";

            return await connection.QueryAsync<FaultEvent>(sql, new { plcId, from, to });
        }

        public async Task<bool> AcknowledgeAsync(int id)
        {
            await using var connection = new NpgsqlConnection(_connectionString);

            const string sql = @"
                UPDATE fault_events
                SET acknowledged_at = now()
                WHERE id = @id AND acknowledged_at IS NULL";

            var rowsAffected = await connection.ExecuteAsync(sql, new { id });
            return rowsAffected > 0;
        }
    }
}

*/