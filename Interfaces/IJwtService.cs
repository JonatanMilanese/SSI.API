// CONTRATO del servicio de generación de tokens JWT (JSON Web Token).
// JWT es el mecanismo de autenticación stateless del sistema: en lugar de guardar sesiones
// en el servidor, el token contiene los datos del usuario (claims) firmados criptográficamente.
// El frontend lo incluye en cada request en el header Authorization: Bearer <token>.
// Implementado por: JwtService (carpeta Services/).
// Registrado en Program.cs con: AddScoped<IJwtService, JwtService>()
using SSI.API.Models;

namespace SSI.API.Interfaces
{
    public interface IJwtService
    {
        // Genera el token JWT firmado con los datos del usuario y sus roles.
        // El token incluye claims: userId, username, email, roles, idAfiliado, idPrestador.
        // Devuelve el token como string y su fecha/hora de expiración.
        Task<(string Token, DateTime Expiration)> GenerarTokenAsync(
            ApplicationUser user,
            IList<string> roles);
    }
}