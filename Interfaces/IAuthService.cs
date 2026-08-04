// CONTRATO del servicio de autenticación.
// Gestiona el flujo completo de login: buscar usuario, verificar contraseña y generar token JWT.
// Es el único punto de entrada para autenticarse en el sistema SSI.
// Implementado por: AuthService (carpeta Services/).
// Registrado en Program.cs con: AddScoped<IAuthService, AuthService>()
using SSI.API.DTOs.Auth;

namespace SSI.API.Interfaces
{
    public interface IAuthService
    {
        // Procesa un intento de login. Recibe usuario/contraseña, valida con Identity y genera JWT.
        // Devuelve null si las credenciales son incorrectas; de lo contrario, devuelve el token y datos del usuario.
        Task<LoginResponseDto?> LoginAsync(LoginRequestDto request);
    }
}