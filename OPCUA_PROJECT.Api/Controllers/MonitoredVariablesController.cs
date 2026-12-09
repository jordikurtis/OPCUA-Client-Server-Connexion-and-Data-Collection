using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using OPCUA_PROJECT.Api.DTOs;
using OPCUA_PROJECT.Api.Models;
using OPCUA_PROJECT.Api.Services;
namespace OPCUA_PROJECT.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class MonitoredVariablesController : ControllerBase
    {
        private readonly IMonitoredVariableService _service;
        public MonitoredVariablesController(IMonitoredVariableService service)
        {
            _service = service;
        }
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var variables = await _service.GetAllAsync();
            return Ok(variables);
        }


        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var variable = await _service.GetByIdAsync(id);
            if (variable == null)
                return NotFound();
            return Ok(variable);
        }
        [HttpPost]
        [Authorize(Roles = Roles.Admin)]
        public async Task<IActionResult> Create([FromBody] MonitoredVariableCreateDto dto)
        {
            if (dto.PlcId <= 0 || string.IsNullOrWhiteSpace(dto.NodeId))
                return BadRequest("PlcId und NodeId sind erforderlich.");
            try
            {
                var created = await _service.CreateAsync(dto);
                return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
            }
            catch (PostgresException ex) when(ex.SqlState == "23505")
            {
                // Violation de la contrainte UNIQUE (plc_id, node_id) —
                // ce NodeId est déjà surveillé pour ce PLC précis.
                return Conflict("Dieser NodeId wird bereits für dieses PLC verwendet.");
            }
            catch (PostgresException ex) when(ex.SqlState == "23503")
            {
                return BadRequest("Ungültige PlcId oder GroupId.");
            }
        }
        [HttpPut("{id}")]
        [Authorize(Roles = Roles.Admin)]
        public async Task<IActionResult> Update(int id, [FromBody] MonitoredVariableUpdateDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.NodeId))
                return BadRequest("NodeId ist erforderlich.");
            try
            {
                var updated = await _service.UpdateAsync(id, dto);
            if (!updated)
                return NotFound();
            return NoContent();
            }
            catch (PostgresException ex) when(ex.SqlState == "23505")
            {
                return Conflict("Dieser NodeId wird bereits für dieses PLC verwendet.");
            }
        }
        [HttpDelete("{id}")]
        [Authorize(Roles = Roles.Admin)]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var deleted = await _service.DeleteAsync(id);
            if (!deleted)
                return NotFound();
            return NoContent();
            }
            catch (PostgresException ex) when(ex.SqlState == "23503")
            {
                return Conflict("Diese Variable kann nicht gelöscht werden, da bereits Messwerte darauf verweisen.");
            }
        }
    }
}
