namespace OPCUA_PROJECT.Api.DTOs
{
    // Jamais de PasswordHash ici : le hash ne sort jamais de l'API.
    public class UserDto
    {
        public int Id { get; set; }
        public string Username { get; set; } = "";
        public string Role { get; set; } = "";
    }
}
