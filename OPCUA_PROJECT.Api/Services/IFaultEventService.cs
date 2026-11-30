using OPCUA_PROJECT.Api.DTOs;

namespace OPCUA_PROJECT.Api.Services
{
    public interface IFaultEventService
    {
        Task<PagedResultDto<FaultEventDto>> GetAllAsync(int? plcId, string? status, int page, int pageSize);
        Task<IEnumerable<FaultEventDto>> GetAllActiveAsync();
        Task<IEnumerable<FaultEventDto>> GetActiveByPlcIdAsync(int plcId);
        Task<IEnumerable<FaultEventDto>> GetHistoryByPlcIdAsync(int plcId, DateTime from, DateTime to);
        Task<bool> AcknowledgeAsync(int id);
        Task<bool> StartProgressAsync(int id);
        Task<bool> ResolveManuallyAsync(int id, string username);
        /*
        // status optionnel : "Offen" | "Quittiert" | "In Bearbeitung" | "Erledigt"
        // (filtré en mémoire, calculé — pas une colonne SQL)
        Task<PagedResultDto<FaultEventDto>> GetAllAsync(int? plcId, string? status);
        //Task<IEnumerable<FaultEventDto>> GetAllAsync(int? plcId, string? status);
        Task<IEnumerable<FaultEventDto>> GetAllActiveAsync();
        Task<IEnumerable<FaultEventDto>> GetActiveByPlcIdAsync(int plcId);
        Task<IEnumerable<FaultEventDto>> GetHistoryByPlcIdAsync(int plcId, DateTime from, DateTime to);
        Task<bool> AcknowledgeAsync(int id);
        Task<bool> StartProgressAsync(int id);
        Task<bool> ResolveManuallyAsync(int id, string username);
        /*   Task<IEnumerable<FaultEventDto>> GetAllActiveAsync();

           Task<IEnumerable<FaultEventDto>> GetActiveByPlcIdAsync(int plcId);

           Task<IEnumerable<FaultEventDto>> GetHistoryByPlcIdAsync(int plcId, DateTime from, DateTime to);

           Task<bool> AcknowledgeAsync(int id);
        */

    }
}
