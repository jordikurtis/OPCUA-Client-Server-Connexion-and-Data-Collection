namespace OPCUA_PROJECT.Api.Models
{
    // Constantes de rôles — utilisées dans les attributs [Authorize(Roles = ...)]
    // pour éviter les fautes de frappe sur des chaînes littérales répétées.
    public static class Roles
    {
        public const string Admin = "Admin";
        public const string Operator = "Operator";
        public const string Instandhaltung = "Instandhaltung";
    }
}
