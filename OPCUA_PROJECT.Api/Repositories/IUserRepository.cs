using OPCUA_PROJECT.Api.Models;

namespace OPCUA_PROJECT.Api.Repositories
{
    public interface IUserRepository
    {
        Task<IEnumerable<User>> GetAllAsync();

        Task<User?> GetByIdAsync(int id);

        Task<User?> GetByUsernameAsync(string username);

        Task<int> CreateAsync(User user);

        Task<bool> UpdateRoleAsync(int id, string role);

        Task<bool> UpdatePasswordAsync(int id, string passwordHash);

        Task<bool> DeleteAsync(int id);

        Task<int> CountAdminsAsync();
    }
}
