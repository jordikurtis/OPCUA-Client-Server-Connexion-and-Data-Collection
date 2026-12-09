using OPCUA_PROJECT.Api.Models;

namespace OPCUA_PROJECT.Api.Repositories
{
    public interface IMeasurementRepository
    {
        Task<IEnumerable<Measurement>> GetLatestAsync();
        // Retourne la page demandée + le total de lignes correspondant au
        // filtre (nécessaire pour calculer le nombre de pages côté frontend).
        Task<(IEnumerable<Measurement> Items, int TotalCount)> GetHistoryAsync(int variableId, DateTime from, DateTime to, int page, int pageSize);
        /*
        Task<IEnumerable<Measurement>> GetLatestAsync();

        Task<IEnumerable<Measurement>> GetHistoryAsync(int variableId,DateTime from,DateTime to);
        */

    }
}
