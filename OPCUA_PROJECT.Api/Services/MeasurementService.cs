using OPCUA_PROJECT.Api.DTOs;
using OPCUA_PROJECT.Api.Repositories;
namespace OPCUA_PROJECT.Api.Services
{
    public class MeasurementService : IMeasurementService
    {
        private readonly IMeasurementRepository _repository;
        public MeasurementService(IMeasurementRepository repository)
        {
            _repository = repository;
        }
        public async Task<IEnumerable<MeasurementDto>> GetLatestAsync()
        {
            var data = await _repository.GetLatestAsync();
            return data.Select(ToDto);
        }
        public async Task<PagedResultDto<MeasurementDto>> GetHistoryAsync(
            int variableId, DateTime from, DateTime to, int page, int pageSize)
        {
            var (items, totalCount) = await _repository.GetHistoryAsync(variableId, from, to, page, pageSize);
            return new PagedResultDto<MeasurementDto>
            {
                Items = items.Select(ToDto).ToList(),
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }
        private static MeasurementDto ToDto(Models.Measurement m) => new()
        {
            VariableId = m.VariableId,
            Value = m.Value,
            Status = m.Status,
            Timestamp = m.SourceTimestamp
        };
    }
}
