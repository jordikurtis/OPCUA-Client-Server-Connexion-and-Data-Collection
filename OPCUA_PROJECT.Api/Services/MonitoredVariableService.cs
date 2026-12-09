using OPCUA_PROJECT.Api.DTOs;
using OPCUA_PROJECT.Api.Models;
using OPCUA_PROJECT.Api.Repositories;

namespace OPCUA_PROJECT.Api.Services
{
    public class MonitoredVariableService : IMonitoredVariableService
    {
        private readonly IMonitoredVariableRepository _repository;

        public MonitoredVariableService(IMonitoredVariableRepository repository)
        {
            _repository = repository;
        }

        public async Task<IEnumerable<MonitoredVariableDto>> GetAllAsync()
        {
            var variables = await _repository.GetAllAsync();
            return variables.Select(ToDto);
        }

        public async Task<IEnumerable<MonitoredVariableDto>> GetByPlcIdAsync(int plcId)
        {
            var variables = await _repository.GetByPlcIdAsync(plcId);
            return variables.Select(ToDto);
        }

        public async Task<MonitoredVariableDto?> GetByIdAsync(int id)
        {
            var variable = await _repository.GetByIdAsync(id);
            return variable == null ? null : ToDto(variable);
        }

        public async Task<MonitoredVariableDto> CreateAsync(MonitoredVariableCreateDto dto)
        {
            var variable = new MonitoredVariable
            {
                PlcId = dto.PlcId,
                GroupId = dto.GroupId,
                NodeName = dto.NodeName,
                VariableName = dto.VariableName,
                NodeId = dto.NodeId,
                DataType = dto.DataType,
                Enabled = dto.Enabled,
                IsFaultIndicator = dto.IsFaultIndicator
            };

            var newId = await _repository.CreateAsync(variable);

            var created = await _repository.GetByIdAsync(newId);
            return ToDto(created!);
        }

        public async Task<bool> UpdateAsync(int id, MonitoredVariableUpdateDto dto)
        {
            var variable = new MonitoredVariable
            {
                NodeName = dto.NodeName,
                VariableName = dto.VariableName,
                NodeId = dto.NodeId,
                DataType = dto.DataType,
                Enabled = dto.Enabled,
                IsFaultIndicator = dto.IsFaultIndicator
            };

            return await _repository.UpdateAsync(id, variable);
        }

        public async Task<bool> DeleteAsync(int id)
        {
            return await _repository.DeleteAsync(id);
        }

        private static MonitoredVariableDto ToDto(MonitoredVariable v) => new()
        {
            Id = v.Id,
            PlcId = v.PlcId,
            PlcName = v.PlcName,
            GroupId = v.GroupId,
            NodeName = v.NodeName,
            VariableName = v.VariableName,
            NodeId = v.NodeId,
            DataType = v.DataType,
            Enabled = v.Enabled,
            IsFaultIndicator = v.IsFaultIndicator
        };
    }
}
