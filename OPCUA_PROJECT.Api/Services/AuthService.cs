using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using OPCUA_PROJECT.Api.DTOs;
using OPCUA_PROJECT.Api.Repositories;

namespace OPCUA_PROJECT.Api.Services
{
    public class AuthService : IAuthService
    {
        private readonly IUserRepository _repository;
        private readonly string _jwtSecret;
        private readonly string _jwtIssuer;
        private readonly int _expiryHours;

        public AuthService(IUserRepository repository, string jwtSecret, string jwtIssuer, int expiryHours = 8)
        {
            _repository = repository;
            _jwtSecret = jwtSecret;
            _jwtIssuer = jwtIssuer;
            _expiryHours = expiryHours;
        }

        public async Task<LoginResponseDto?> LoginAsync(LoginDto dto)
        {
            var user = await _repository.GetByUsernameAsync(dto.Username);
            if (user == null)
                return null;

            // BCrypt.Verify compare le mot de passe en clair au hash stocké —
            // jamais l'inverse, le hash n'est jamais décodé.
            if (!BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
                return null;

            var expiresAt = DateTime.UtcNow.AddHours(_expiryHours);

            var claims = new[]
            {
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Role, user.Role),
            };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSecret));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _jwtIssuer,
                audience: _jwtIssuer,
                claims: claims,
                expires: expiresAt,
                signingCredentials: creds);

            return new LoginResponseDto
            {
                Token = new JwtSecurityTokenHandler().WriteToken(token),
                Username = user.Username,
                Role = user.Role,
                ExpiresAt = expiresAt
            };
        }
    }
}
