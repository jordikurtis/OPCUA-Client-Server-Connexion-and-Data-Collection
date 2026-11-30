using OPCUA_PROJECT.Api.DTOs;
using OPCUA_PROJECT.Api.Models;
using OPCUA_PROJECT.Api.Repositories;

namespace OPCUA_PROJECT.Api.Services
{
    // Rappel : à renommer FaultEventService.cs une fois placé dans
    // OPCUA_API/Services/ — nommé différemment ici pour ne pas écraser la
    // version collecteur (même nom de fichier, projets différents).
    public class FaultEventService : IFaultEventService
    {
        private readonly IFaultEventRepository _repository;
        private readonly IUserRepository _userRepository;

        public FaultEventService(IFaultEventRepository repository, IUserRepository userRepository)
        {
            _repository = repository;
            _userRepository = userRepository;
        }

        //
        public async Task<PagedResultDto<FaultEventDto>> GetAllAsync(int? plcId, string? status, int page, int pageSize)

        {
            var (items, totalCount) = await _repository.GetAllPagedAsync(plcId, status, page, pageSize);
            return new PagedResultDto<FaultEventDto>
            {
                Items = items.Select(ToDto).ToList(),
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            };
        }
        //


/*
       public async Task<IEnumerable<FaultEventDto>> GetAllAsync(int? plcId, string? status)
        {
            var events = await _repository.GetAllAsync(plcId);
            var dtos = events.Select(ToDto);

            // Filtre par statut calculé (Offen/Quittiert/In Bearbeitung/Erledigt) —
            // pas une colonne SQL, donc filtré ici plutôt que côté repository.
            if (!string.IsNullOrWhiteSpace(status))
                dtos = dtos.Where(d => d.Status == status);

            return dtos;
        }
        */
        public async Task<IEnumerable<FaultEventDto>> GetAllActiveAsync()
        {
            var events = await _repository.GetAllActiveAsync();
            return events.Select(ToDto);
        }

        public async Task<IEnumerable<FaultEventDto>> GetActiveByPlcIdAsync(int plcId)
        {
            var events = await _repository.GetActiveByPlcIdAsync(plcId);
            return events.Select(ToDto);
        }

        public async Task<IEnumerable<FaultEventDto>> GetHistoryByPlcIdAsync(int plcId, DateTime from, DateTime to)
        {
            var events = await _repository.GetHistoryByPlcIdAsync(plcId, from, to);
            return events.Select(ToDto);
        }

        public async Task<bool> AcknowledgeAsync(int id)
        {
            return await _repository.AcknowledgeAsync(id);
        }

        public async Task<bool> StartProgressAsync(int id)
        {
            return await _repository.StartProgressAsync(id);
        }

        public async Task<bool> ResolveManuallyAsync(int id, string username)
        {
            if (string.IsNullOrWhiteSpace(username))
                return false;

            var user = await _userRepository.GetByUsernameAsync(username);
            if (user == null)
                return false;

            return await _repository.ResolveManuallyAsync(id, user.Id);
        }

        private static FaultEventDto ToDto(FaultEvent e) => new()
        {
            Id = e.Id,
            PlcId = e.PlcId,
            PlcName = e.PlcName,
            VariableId = e.VariableId,
            VariableName = e.VariableName,
            FaultCode = e.FaultCode,
            Severity = e.Severity,
            OccurredAt = e.OccurredAt,
            AcknowledgedAt = e.AcknowledgedAt,
            InProgressAt = e.InProgressAt,
            ClearedAt = e.ClearedAt,
            ClearedByUsername = e.ClearedByUsername,
            Status = e.Status
        };
        /*
        private static string ComputeStatus(FaultEvent e)
        {
            if (e.ClearedAt != null) return "Erledigt";
            if (e.InProgressAt != null) return "In Bearbeitung";
            if (e.AcknowledgedAt != null) return "Quittiert";
            return "Offen";
        }
        */
    }
}


/*
using OPCUA_PROJECT.Api.DTOs;
using OPCUA_PROJECT.Api.Models;
using OPCUA_PROJECT.Api.Repositories;

namespace OPCUA_PROJECT.Api.Services
{
    // Rappel : à renommer FaultEventService.cs une fois placé dans
    // OPCUA_API/Services/ — nommé différemment ici pour ne pas écraser la
    // version collecteur (même nom de fichier, projets différents).
    public class FaultEventService : IFaultEventService
    {
        private readonly IFaultEventRepository _repository;
        private readonly IUserRepository _userRepository;

        public FaultEventService(IFaultEventRepository repository, IUserRepository userRepository)
        {
            _repository = repository;
            _userRepository = userRepository;
        }

        public async Task<IEnumerable<FaultEventDto>> GetAllAsync(int? plcId, string? status)
        {
            IEnumerable<FaultEvent> events;

            if (!string.IsNullOrEmpty(status) && status.Equals("active", StringComparison.OrdinalIgnoreCase))
            {
                events = plcId.HasValue
                    ? await _repository.GetActiveByPlcIdAsync(plcId.Value)
                    : await _repository.GetAllActiveAsync();
            }
            else
            {
                events = await _repository.GetAllAsync(plcId);
            }

            return events.Select(ToDto);
        }

        public async Task<IEnumerable<FaultEventDto>> GetAllActiveAsync()
        {
            var events = await _repository.GetAllActiveAsync();
            return events.Select(ToDto);
        }

        public async Task<IEnumerable<FaultEventDto>> GetActiveByPlcIdAsync(int plcId)
        {
            var events = await _repository.GetActiveByPlcIdAsync(plcId);
            return events.Select(ToDto);
        }

        public async Task<IEnumerable<FaultEventDto>> GetHistoryByPlcIdAsync(int plcId, DateTime from, DateTime to)
        {
            var events = await _repository.GetHistoryByPlcIdAsync(plcId, from, to);
            return events.Select(ToDto);
        }

        public async Task<bool> AcknowledgeAsync(int id)
        {
            return await _repository.AcknowledgeAsync(id);
        }

        public async Task<bool> StartProgressAsync(int id)
        {
            return await _repository.StartProgressAsync(id);
        }

        public async Task<bool> ResolveManuallyAsync(int id, string username)
        {
            if (string.IsNullOrWhiteSpace(username))
                return false;

            var user = await _userRepository.GetByUsernameAsync(username);
            if (user == null)
                return false;

            return await _repository.ResolveManuallyAsync(id, user.Id);
        }

        private static FaultEventDto ToDto(FaultEvent e) => new()
        {
            Id = e.Id,
            PlcId = e.PlcId,
            PlcName = e.PlcName,
            VariableId = e.VariableId,
            VariableName = e.VariableName,
            FaultCode = e.FaultCode,
            Severity = e.Severity,
            OccurredAt = e.OccurredAt,
            ClearedAt = e.ClearedAt,
            AcknowledgedAt = e.AcknowledgedAt
        };
    }
}
*/
/*using OPCUA_PROJECT.Api.DTOs;
using OPCUA_PROJECT.Api.Models;
using OPCUA_PROJECT.Api.Repositories;

namespace OPCUA_PROJECT.Api.Services
{
    // Rappel : à renommer FaultEventService.cs une fois placé dans
    // OPCUA_API/Services/ — nommé différemment ici pour ne pas écraser la
    // version collecteur (même nom de fichier, projets différents).
    public class FaultEventService : IFaultEventService
    {
        private readonly IFaultEventRepository _repository;

        public FaultEventService(IFaultEventRepository repository)
        {
            _repository = repository;
        }

        public async Task<IEnumerable<FaultEventDto>> GetAllActiveAsync()
        {
            var events = await _repository.GetAllActiveAsync();
            return events.Select(ToDto);
        }

        public async Task<IEnumerable<FaultEventDto>> GetActiveByPlcIdAsync(int plcId)
        {
            var events = await _repository.GetActiveByPlcIdAsync(plcId);
            return events.Select(ToDto);
        }

        public async Task<IEnumerable<FaultEventDto>> GetHistoryByPlcIdAsync(int plcId, DateTime from, DateTime to)
        {
            var events = await _repository.GetHistoryByPlcIdAsync(plcId, from, to);
            return events.Select(ToDto);
        }

        public async Task<bool> AcknowledgeAsync(int id)
        {
            return await _repository.AcknowledgeAsync(id);
        }

        private static FaultEventDto ToDto(FaultEvent e) => new()
        {
            Id = e.Id,
            PlcId = e.PlcId,
            PlcName = e.PlcName,
            VariableId = e.VariableId,
            VariableName = e.VariableName,
            FaultCode = e.FaultCode,
            Severity = e.Severity,
            OccurredAt = e.OccurredAt,
            ClearedAt = e.ClearedAt,
            AcknowledgedAt = e.AcknowledgedAt
        };
    }
}
*/