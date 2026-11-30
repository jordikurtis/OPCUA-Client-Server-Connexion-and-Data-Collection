using OPCUA_PROJECT.Api.DTOs;
using OPCUA_PROJECT.Api.Models;
using OPCUA_PROJECT.Api.Repositories;

namespace OPCUA_PROJECT.Api.Services
{
    // Règles métier signalées par exceptions :
    //  - ArgumentException        -> donnée invalide (400 côté Controller)
    //  - InvalidOperationException -> opération interdite (409 côté Controller)
    public class UserService : IUserService
    {
        private const int MinPasswordLength = 8;
        private const int BcryptWorkFactor = 11;

        private static readonly string[] ValidRoles =
            { Roles.Admin, Roles.Operator, Roles.Instandhaltung };

        private readonly IUserRepository _repository;

        public UserService(IUserRepository repository)
        {
            _repository = repository;
        }

        public async Task<IEnumerable<UserDto>> GetAllAsync()
        {
            var users = await _repository.GetAllAsync();
            return users.Select(ToDto);
        }

        public async Task<UserDto> CreateAsync(UserCreateDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Username))
                throw new ArgumentException("Benutzername ist erforderlich.");

            ValidateRole(dto.Role);
            ValidatePassword(dto.Password);

            var user = new User
            {
                Username = dto.Username.Trim(),
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password, BcryptWorkFactor),
                Role = dto.Role
            };

            user.Id = await _repository.CreateAsync(user);
            return ToDto(user);
        }

        public async Task<bool> UpdateAsync(int id, UserUpdateDto dto)
        {
            ValidateRole(dto.Role);

            var existing = await _repository.GetByIdAsync(id);
            if (existing == null)
                return false;

            // Ne pas retirer le rôle Admin au dernier Admin : sinon plus
            // personne ne pourrait gérer les comptes.
            if (existing.Role == Roles.Admin && dto.Role != Roles.Admin
                && await _repository.CountAdminsAsync() <= 1)
                throw new InvalidOperationException("Der letzte Admin kann nicht herabgestuft werden.");

            await _repository.UpdateRoleAsync(id, dto.Role);

            if (!string.IsNullOrEmpty(dto.Password))
            {
                ValidatePassword(dto.Password);
                await _repository.UpdatePasswordAsync(id, BCrypt.Net.BCrypt.HashPassword(dto.Password, BcryptWorkFactor));
            }

            return true;
        }

        public async Task<bool> DeleteAsync(int id, string currentUsername)
        {
            var existing = await _repository.GetByIdAsync(id);
            if (existing == null)
                return false;

            if (existing.Username == currentUsername)
                throw new InvalidOperationException("Das eigene Konto kann nicht gelöscht werden.");

            if (existing.Role == Roles.Admin && await _repository.CountAdminsAsync() <= 1)
                throw new InvalidOperationException("Der letzte Admin kann nicht gelöscht werden.");

            return await _repository.DeleteAsync(id);
        }

        public async Task<bool> ChangeOwnPasswordAsync(string username, ChangePasswordDto dto)
        {
            var user = await _repository.GetByUsernameAsync(username);
            if (user == null)
                return false;

            // Ancien mot de passe exigé : un poste laissé ouvert ne suffit
            // pas à changer le mot de passe de quelqu'un.
            if (!BCrypt.Net.BCrypt.Verify(dto.CurrentPassword, user.PasswordHash))
                return false;

            ValidatePassword(dto.NewPassword);

            return await _repository.UpdatePasswordAsync(
                user.Id, BCrypt.Net.BCrypt.HashPassword(dto.NewPassword, BcryptWorkFactor));
        }

        private static void ValidateRole(string role)
        {
            if (!ValidRoles.Contains(role))
                throw new ArgumentException("Ungültige Rolle.");
        }

        private static void ValidatePassword(string password)
        {
            if (string.IsNullOrEmpty(password) || password.Length < MinPasswordLength)
                throw new ArgumentException($"Das Passwort muss mindestens {MinPasswordLength} Zeichen lang sein.");
        }

        private static UserDto ToDto(User u) => new()
        {
            Id = u.Id,
            Username = u.Username,
            Role = u.Role
        };
    }
}
