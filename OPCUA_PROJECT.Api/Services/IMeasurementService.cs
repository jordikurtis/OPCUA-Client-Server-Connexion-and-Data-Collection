using OPCUA_PROJECT.Api.DTOs;

namespace OPCUA_PROJECT.Api.Services
{
    public interface IMeasurementService
    {
        Task<IEnumerable<MeasurementDto>> GetLatestAsync();
        Task<PagedResultDto<MeasurementDto>> GetHistoryAsync(int variableId, DateTime from, DateTime to, int page, int pageSize);
    }
    /*
    Task<IEnumerable<MeasurementDto>>GetLatestAsync();

    Task<IEnumerable<MeasurementDto>>GetHistoryAsync(int variableId,DateTime from,DateTime to);
}
    */
}

