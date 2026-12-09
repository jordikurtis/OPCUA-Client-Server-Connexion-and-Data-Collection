using OPCUA_PROJECT.Api.DTOs;
namespace OPCUA_PROJECT.Api.Services
{
    public interface IMonitoredVariableService
    {
        Task<IEnumerable<MonitoredVariableDto>> GetAllAsync();
        Task<IEnumerable<MonitoredVariableDto>> GetByPlcIdAsync(int plcId);
        Task<MonitoredVariableDto?> GetByIdAsync(int id);
        Task<MonitoredVariableDto> CreateAsync(MonitoredVariableCreateDto dto);
        Task<bool> UpdateAsync(int id, MonitoredVariableUpdateDto dto);
        Task<bool> DeleteAsync(int id);
    }
}
