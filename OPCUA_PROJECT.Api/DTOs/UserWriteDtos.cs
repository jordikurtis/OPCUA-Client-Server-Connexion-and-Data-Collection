namespace OPCUA_PROJECT.Api.DTOs
{
    public class UserCreateDto
    {
        public string Username { get; set; } = "";
        public string Password { get; set; } = "";
        public string Role { get; set; } = "";
    }

    // Password vide/null = mot de passe inchangé (même principe que
    // EndpointUrl sur PlcConfigUpdateDto).
    public class UserUpdateDto
    {
        public string Role { get; set; } = "";
        public string? Password { get; set; }
    }

    public class ChangePasswordDto
    {
        public string CurrentPassword { get; set; } = "";
        public string NewPassword { get; set; } = "";
    }
}
