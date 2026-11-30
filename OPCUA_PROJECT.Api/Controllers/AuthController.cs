using Microsoft.AspNetCore.Mvc;
using OPCUA_PROJECT.Api.DTOs;
using OPCUA_PROJECT.Api.Services;

namespace OPCUA_PROJECT.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _service;

        public AuthController(IAuthService service)
        {
            _service = service;
        }

        // POST api/auth/login — seul endpoint public de toute l'API (pas de
        // [Authorize] ici, logiquement : il faut pouvoir se connecter sans
        // être déjà connecté).
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginDto dto)
        {
            var result = await _service.LoginAsync(dto);
            if (result == null)
                return Unauthorized("Ungültiger Benutzername oder Passwort.");

            return Ok(result);
        }
    }
}
