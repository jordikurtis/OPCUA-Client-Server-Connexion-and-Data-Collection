using Dapper;
using Npgsql;
using OPCUA_PROJECT.Api.Models;
namespace OPCUA_PROJECT.Api.Repositories
{
    public class MeasurementRepository : IMeasurementRepository
    {
        private readonly string _connectionString;
        public MeasurementRepository(string connectionString)
        {
            _connectionString = connectionString;
        }
        public async Task<IEnumerable<Measurement>> GetLatestAsync()
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            // DISTINCT ON (variable_id) : garde une seule ligne par variable —
            // la plus récente.
            const string sql = @"
                SELECT DISTINCT ON (variable_id)
                    id,
                    variable_id      AS VariableId,
                    value,
                    status,
                    source_timestamp AS SourceTimestamp,
                    inserted_at      AS InsertedAt
                FROM measurements
                ORDER BY variable_id, source_timestamp DESC";
            return await connection.QueryAsync<Measurement>(sql);
        }
        public async Task<(IEnumerable<Measurement> Items, int TotalCount)> GetHistoryAsync(
            int variableId, DateTime from, DateTime to, int page, int pageSize)
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            // Pagination SQL (LIMIT/OFFSET) — cette table peut devenir très
            // volumineuse avec un SPS réel en continu (contrairement à
            // fault_events, qui reste petite), donc la pagination doit se
            // faire en base, pas après avoir tout chargé en mémoire.
            const string countSql = @"
                SELECT COUNT(*)
                FROM measurements
                WHERE variable_id = @variableId AND source_timestamp BETWEEN @from AND @to";
            var totalCount = await connection.ExecuteScalarAsync<int>(
                countSql, new { variableId, from, to });
            const string pageSql = @"
                SELECT
                    id,
                    variable_id      AS VariableId,
                    value,
                    status,
                    source_timestamp AS SourceTimestamp,
                    inserted_at      AS InsertedAt
                FROM measurements
                WHERE variable_id = @variableId AND source_timestamp BETWEEN @from AND @to
                ORDER BY source_timestamp
                LIMIT @pageSize OFFSET @offset";
            var offset = (page - 1) * pageSize;
            var items = await connection.QueryAsync<Measurement>(
                pageSql, new { variableId, from, to, pageSize, offset });
            return (items, totalCount);
        }
    }
}
