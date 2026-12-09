using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OPCUA_PROJECT.Api.Services;
namespace OPCUA_PROJECT.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class MeasurementsController : ControllerBase
    {
        private readonly IMeasurementService _service;
        public MeasurementsController(IMeasurementService service)
        {
            _service = service;
        }
        [HttpGet("latest")]
        public async Task<IActionResult> GetLatest()
        {
            var data = await _service.GetLatestAsync();
            return Ok(data);
        }
        // GET api/measurements/history?variableId=5&from=...&to=...&page=1&pageSize=2000
        [HttpGet("history")]
        public async Task<IActionResult> GetHistory(int variableId, DateTime from, DateTime to, int page = 1, int pageSize = 2000)
        {
            if (page < 1) page = 1;
            if (pageSize is < 1 or > 5000) pageSize = 2000;

            var result = await _service.GetHistoryAsync(variableId, from, to, page, pageSize);
            return Ok(result);
        }
    }
}
