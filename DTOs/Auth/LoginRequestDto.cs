// DTO de REQUEST de inicio de sesión.
// Se usa como body del request POST /api/auth/login.
// Es el único DTO que no requiere autenticación previa (endpoint público).
// El campo Usuario acepta tanto el nombre de usuario como el correo electrónico.
using System.ComponentModel.DataAnnotations;

namespace SSI.API.DTOs.Auth
{
    public class LoginRequestDto
    {
        // Nombre de usuario O correo electrónico. IAuthRepository busca por ambos campos.
        [Required(ErrorMessage = "El usuario o correo electrónico es obligatorio.")]
        public string Usuario { get; set; } = string.Empty;

        // Contraseña en texto plano. El repositorio la verifica contra el hash almacenado por Identity.
        // NUNCA se almacena en texto plano: Identity usa PasswordHasher para la verificación.
        [Required(ErrorMessage = "La contraseña es obligatoria.")]
        public string Password { get; set; } = string.Empty;
    }
}