using Dapper;
using Npgsql;
using OPCUA_PROJECT.Api.Models;

namespace OPCUA_PROJECT.Api.Repositories
{
    public class UserRepository : IUserRepository
    {
        private readonly string _connectionString;

        public UserRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        private const string SelectBase = @"
            SELECT
                id,
                username,
                password_hash AS PasswordHash,
                role
            FROM users";

        public async Task<IEnumerable<User>> GetAllAsync()
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            return await connection.QueryAsync<User>(SelectBase + " ORDER BY id");
        }

        public async Task<User?> GetByIdAsync(int id)
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            return await connection.QueryFirstOrDefaultAsync<User>(SelectBase + " WHERE id = @id", new { id });
        }

        public async Task<User?> GetByUsernameAsync(string username)
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            return await connection.QueryFirstOrDefaultAsync<User>(SelectBase + " WHERE username = @username", new { username });
        }

        public async Task<int> CreateAsync(User user)
        {
            await using var connection = new NpgsqlConnection(_connectionString);

            const string sql = @"
                INSERT INTO users (username, password_hash, role)
                VALUES (@Username, @PasswordHash, @Role)
                RETURNING id";

            return await connection.ExecuteScalarAsync<int>(sql, user);
        }

        public async Task<bool> UpdateRoleAsync(int id, string role)
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            var rows = await connection.ExecuteAsync("UPDATE users SET role = @role WHERE id = @id", new { id, role });
            return rows > 0;
        }

        public async Task<bool> UpdatePasswordAsync(int id, string passwordHash)
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            var rows = await connection.ExecuteAsync("UPDATE users SET password_hash = @passwordHash WHERE id = @id", new { id, passwordHash });
            return rows > 0;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            var rows = await connection.ExecuteAsync("DELETE FROM users WHERE id = @id", new { id });
            return rows > 0;
        }

        public async Task<int> CountAdminsAsync()
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            return await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM users WHERE role = 'Admin'");
        }
    }
}
