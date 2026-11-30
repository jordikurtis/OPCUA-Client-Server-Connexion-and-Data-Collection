using OPCUA_PROJECT.Api.Models;

namespace OPCUA_PROJECT.Api.Repositories
{
    public interface IFaultEventRepository
    {
        // Listing complet (section Fehlerbehandlung) — filtre optionnel par
        // PLC ; le filtre par statut se fait côté service (statut calculé,
        // pas une colonne).
        // Section Fehlerbehandlung — paginé, filtrable par PLC et par
        // statut (calculé en SQL, voir SelectStatusCase dans l'implémentation).
        Task<(IEnumerable<FaultEvent> Items, int TotalCount)> GetAllPagedAsync(int? plcId, string? status, int page, int pageSize);
        Task<IEnumerable<FaultEvent>> GetAllActiveAsync();
        Task<IEnumerable<FaultEvent>> GetActiveByPlcIdAsync(int plcId);
        Task<IEnumerable<FaultEvent>> GetHistoryByPlcIdAsync(int plcId, DateTime from, DateTime to);

        //Task<IEnumerable<FaultEvent>> GetAllAsync(int? plcId);
        //Task<IEnumerable<FaultEvent>> GetHistoryByPlcIdAsync(int plcId, DateTime from, DateTime to);
        Task<bool> AcknowledgeAsync(int id);
        Task<bool> StartProgressAsync(int id);
        Task<bool> ResolveManuallyAsync(int id, int userId);
        
    }
}
