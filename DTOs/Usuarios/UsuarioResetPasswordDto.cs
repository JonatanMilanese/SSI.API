// DTO para que un ADMINISTRADOR resetee la contraseña de otro usuario.
// Se usa como body del request POST /api/usuarios/{id}/reset-password (endpoint exclusivo de Administrador).
// Corresponde al método ResetearPasswordAsync en IUsuarioPasswordService.
// Diferencia clave con UsuarioCambiarPasswordDto:
//   - Este DTO NO requiere PasswordActual: el administrador puede cambiar la clave
//     de cualquier usuario sin conocer la contraseña vigente.
//   - UsuarioCambiarPasswordDto: el propio usuario cambia su clave y debe proveer la actual.
// Identity procesa el reset usando GeneratePasswordResetTokenAsync + ResetPasswordAsync internamente.
using System.ComponentModel.DataAnnotations;

namespace SSI.API.DTOs.Usuarios
{
    public class UsuarioResetPasswordDto
    {
        // Nueva contraseña para el usuario. Identity la hashea con PasswordHasher antes de guardarla.
        // Mínimo 6 caracteres. Identity aplica además sus reglas de complejidad configuradas en Program.cs.
        [Required(
            ErrorMessage =
                "La nueva contraseña es obligatoria.")]
        [StringLength(
            100,
            MinimumLength = 6,
            ErrorMessage =
                "La contraseña debe tener al menos 6 caracteres.")]
        public string NuevaPassword { get; set; } =
            string.Empty;

        // Confirmación de la nueva contraseña. Debe coincidir exactamente con NuevaPassword.
        // [Compare] valida en servidor antes de invocar al servicio.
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
