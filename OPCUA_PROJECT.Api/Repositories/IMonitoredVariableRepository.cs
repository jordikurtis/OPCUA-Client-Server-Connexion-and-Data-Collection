using OPCUA_PROJECT.Api.Models;
namespace OPCUA_PROJECT.Api.Repositories
{
    public interface IMonitoredVariableRepository
    {
        Task<IEnumerable<MonitoredVariable>> GetAllAsync();
        Task<IEnumerable<MonitoredVariable>> GetByPlcIdAsync(int plcId);
        Task<MonitoredVariable?> GetByIdAsync(int id);
        Task<int> CreateAsync(MonitoredVariable variable);
        Task<bool> UpdateAsync(int id, MonitoredVariable variable);
        Task<bool> DeleteAsync(int id);
    }
}
