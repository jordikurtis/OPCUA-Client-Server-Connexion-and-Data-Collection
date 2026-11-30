using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using OPCUA_PROJECT.Api.Models;
using OPCUA_PROJECT.Api.Services;
namespace OPCUA_PROJECT.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class FaultEventsController : ControllerBase
    {
        private readonly IFaultEventService _service;
        public FaultEventsController(IFaultEventService service)
        {
            _service = service;
        }
        // GET api/faultevents?plcId=5&status=Offen&page=1&pageSize=25
        // Section Fehlerbehandlung dédiée — réservée à Admin/Instandhaltung.
        [HttpGet]
        [Authorize(Roles = $"{Roles.Admin},{Roles.Instandhaltung}")]
        public async Task<IActionResult> GetAll(int? plcId, string? status, int page = 1, int pageSize = 25)
        {
            if (page < 1) page = 1;
            if (pageSize is < 1 or > 200) pageSize = 25;
            var result = await _service.GetAllAsync(plcId, status, page, pageSize);
            return Ok(result);
        }
        // GET api/faultevents/active — tous PLCs (Dashboard, /plcs)
        [HttpGet("active")]
        public async Task<IActionResult> GetAllActive()
        {
            var events = await _service.GetAllActiveAsync();
            return Ok(events);
        }
        // GET api/faultevents/plc/5/active
        [HttpGet("plc/{plcId}/active")]
        public async Task<IActionResult> GetActive(int plcId)
        {
        var events = await _service.GetActiveByPlcIdAsync(plcId);
            return Ok(events);
        }
        // GET api/faultevents/plc/5/history?from=...&to=...
        [HttpGet("plc/{plcId}/history")]
        public async Task<IActionResult> GetHistory(int plcId, DateTime from, DateTime to)
        {
            var events = await _service.GetHistoryByPlcIdAsync(plcId, from, to);
            return Ok(events);
        }
        // PUT api/faultevents/12/acknowledge
        [HttpPut("{id}/acknowledge")]
        [Authorize(Roles = $"{Roles.Admin},{Roles.Instandhaltung}")]
        public async Task<IActionResult> Acknowledge(int id)
        {
            var acknowledged = await _service.AcknowledgeAsync(id);
            if (!acknowledged)
                return NotFound();
            return NoContent();
        }
        // PUT api/faultevents/12/start-progress
        [HttpPut("{id}/start-progress")]
        [Authorize(Roles = $"{Roles.Admin},{Roles.Instandhaltung}")]
        public async Task<IActionResult> StartProgress(int id)
        {
            var started = await _service.StartProgressAsync(id);
            if (!started)
                return NotFound();
            return NoContent();
        }
        // PUT api/faultevents/12/resolve
        [HttpPut("{id}/resolve")]
        [Authorize(Roles = $"{Roles.Admin},{Roles.Instandhaltung}")]
        public async Task<IActionResult> Resolve(int id)
        {
            var resolved = await _service.ResolveManuallyAsync(id, User.Identity?.Name ?? "");
            if (!resolved)
                return NotFound();
            return NoContent();
        }
    }
}


/*using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OPCUA_PROJECT.Api.Models;
using OPCUA_PROJECT.Api.Services;
namespace OPCUA_PROJECT.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class FaultEventsController : ControllerBase
    {
        private readonly IFaultEventService _service;
        public FaultEventsController(IFaultEventService service)
        {
            _service = service;
        }
        // GET api/faultevents?plcId=5&status=Offen
        // Section Fehlerbehandlung dédiée — réservée à Admin/Instandhaltung.
        [HttpGet]
        [Authorize(Roles = $"{Roles.Admin},{Roles.Instandhaltung}")]
        public async Task<IActionResult> GetAll(int? plcId, string? status)
        {
            var events = await _service.GetAllAsync(plcId, status);
            return Ok(events);
        }
        // GET api/faultevents/active — tous PLCs (Dashboard, /plcs)
        [HttpGet("active")]
        public async Task<IActionResult> GetAllActive()
        {
            var events = await _service.GetAllActiveAsync();
            return Ok(events);
        }
        // GET api/faultevents/plc/5/active
        [HttpGet("plc/{plcId}/active")]
        public async Task<IActionResult> GetActive(int plcId)
        {
            var events = await _service.GetActiveByPlcIdAsync(plcId);
            return Ok(events);
        }
        // GET api/faultevents/plc/5/history?from=...&to=...
        [HttpGet("plc/{plcId}/history")]
        public async Task<IActionResult> GetHistory(int plcId, DateTime from, DateTime to)
        {
            var events = await _service.GetHistoryByPlcIdAsync(plcId, from, to);
            return Ok(events);
        }
        // PUT api/faultevents/12/acknowledge
        [HttpPut("{id}/acknowledge")]
        [Authorize(Roles = $"{Roles.Admin},{Roles.Instandhaltung}")]
        public async Task<IActionResult> Acknowledge(int id)
        {
            var acknowledged = await _service.AcknowledgeAsync(id);
            if (!acknowledged)
                return NotFound();
            return NoContent();
        }
        // PUT api/faultevents/12/start-progress
        [HttpPut("{id}/start-progress")]
        [Authorize(Roles = $"{Roles.Admin},{Roles.Instandhaltung}")]
        public async Task<IActionResult> StartProgress(int id)
        {
            var started = await _service.StartProgressAsync(id);
            if (!started)
                return NotFound();
            return NoContent();
        }
        // PUT api/faultevents/12/resolve — fermeture manuelle, indépendante
        // du signal PLC (voir FaultEvent.ClearedBy).
        [HttpPut("{id}/resolve")]
        [Authorize(Roles = $"{Roles.Admin},{Roles.Instandhaltung}")]
        public async Task<IActionResult> Resolve(int id)
        {
            var resolved = await _service.ResolveManuallyAsync(id, User.Identity?.Name ?? "");
            if (!resolved)
                return NotFound();
            return NoContent();
        }
    }
}

*/