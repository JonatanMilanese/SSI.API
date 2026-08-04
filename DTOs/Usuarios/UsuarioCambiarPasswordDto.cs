// DTO para que un usuario cambie su PROPIA contraseña.
// Se usa como body del request POST /api/usuarios/cambiar-password (o similar endpoint autenticado).
// Corresponde al método CambiarPasswordPropiaAsync en IUsuarioPasswordService.
// Diferencia clave con UsuarioResetPasswordDto:
//   - Este DTO requiere PasswordActual (el usuario debe conocer su contraseña vigente).
//   - UsuarioResetPasswordDto es para que un Administrador resetee la clave de otro usuario sin conocerla.
// La validación [Compare] entre NuevaPassword y ConfirmarNuevaPassword se realiza en el lado servidor
// antes de llamar al servicio, evitando que se actualice con un error tipográfico.
using System.ComponentModel.DataAnnotations;

namespace SSI.API.DTOs.Usuarios
{
    public class UsuarioCambiarPasswordDto
    {
        // Contraseña actual del usuario. ASP.NET Core Identity la verifica antes de permitir el cambio.
        // Si es incorrecta, Identity rechaza la operación aunque las demás validaciones pasen.
        [Required(
            ErrorMessage =
                "La contraseña actual es obligatoria.")]
        public string PasswordActual { get; set; } =
            string.Empty;

        // Nueva contraseña deseada. Mínimo 6 caracteres, máximo 100.
        // Identity aplica además sus propias reglas (mayúsculas, dígitos, caracteres especiales)
        // configuradas en Program.cs vía options.Password.
        [Required(
            ErrorMessage =
                "La nueva contraseña es obligatoria.")]
        [StringLength(
            100,
            MinimumLength = 6,
            ErrorMessage =
                "La nueva contraseña debe tener al menos 6 caracteres.")]
        public string NuevaPassword { get; set; } =
            string.Empty;

        // Confirmación de la nueva contraseña. Debe coincidir exactamente con NuevaPassword.
        // [Compare] realiza la validación en servidor: si difieren, el ModelState falla antes de llamar al servicio.
        [Required(
            ErrorMessage =
                "La confirmación de contraseña es obligatoria.")]
        [Compare(
            nameof(NuevaPassword),
            ErrorMessage =
                "Las contraseñas no coinciden.")]
        public string ConfirmarNuevaPassword { get; set; } =
            string.Empty;
    }
}
