using Dapper;
using Npgsql;
using OPCUA_PROJECT.Api.Models;

namespace OPCUA_PROJECT.Api.Repositories
{
    public class MonitoredVariableRepository : IMonitoredVariableRepository
    {
        private readonly string _connectionString;

        public MonitoredVariableRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        private const string SelectBase = @"
            SELECT
                mv.id,
                mv.plc_id            AS PlcId,
                pc.name              AS PlcName,
                mv.group_id          AS GroupId,
                mv.node_name         AS NodeName,
                mv.variable_name     AS VariableName,
                mv.node_id           AS NodeId,
                mv.data_type         AS DataType,
                mv.enabled,
                mv.is_fault_indicator AS IsFaultIndicator
            FROM monitored_variables mv
            JOIN plc_configs pc ON pc.id = mv.plc_id";

        public async Task<IEnumerable<MonitoredVariable>> GetAllAsync()
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            var sql = SelectBase + " ORDER BY mv.id";
            return await connection.QueryAsync<MonitoredVariable>(sql);
        }

        public async Task<IEnumerable<MonitoredVariable>> GetByPlcIdAsync(int plcId)
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            var sql = SelectBase + " WHERE mv.plc_id = @plcId ORDER BY mv.id";
            return await connection.QueryAsync<MonitoredVariable>(sql, new { plcId });
        }

        public async Task<MonitoredVariable?> GetByIdAsync(int id)
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            var sql = SelectBase + " WHERE mv.id = @id";
            return await connection.QueryFirstOrDefaultAsync<MonitoredVariable>(sql, new { id });
        }

        public async Task<int> CreateAsync(MonitoredVariable variable)
        {
            await using var connection = new NpgsqlConnection(_connectionString);

            const string sql = @"
                INSERT INTO monitored_variables
                    (plc_id, group_id, node_name, variable_name, node_id, data_type, enabled, is_fault_indicator)
                VALUES
                    (@PlcId, @GroupId, @NodeName, @VariableName, @NodeId, @DataType, @Enabled, @IsFaultIndicator)
                RETURNING id";

            return await connection.ExecuteScalarAsync<int>(sql, variable);
        }

        public async Task<bool> UpdateAsync(int id, MonitoredVariable variable)
        {
            await using var connection = new NpgsqlConnection(_connectionString);

            const string sql = @"
                UPDATE monitored_variables
                SET
                    node_name           = @NodeName,
                    variable_name       = @VariableName,
                    node_id             = @NodeId,
                    data_type           = @DataType,
                    enabled             = @Enabled,
                    is_fault_indicator  = @IsFaultIndicator
                WHERE id = @Id";

            var rowsAffected = await connection.ExecuteAsync(sql, new
            {
                Id = id,
                variable.NodeName,
                variable.VariableName,
                variable.NodeId,
                variable.DataType,
                variable.Enabled,
                variable.IsFaultIndicator
            });

            return rowsAffected > 0;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            const string sql = "DELETE FROM monitored_variables WHERE id = @id";
            var rowsAffected = await connection.ExecuteAsync(sql, new { id });
            return rowsAffected > 0;
        }
    }
}
