// DTO de ACTUALIZACIÓN de un Usuario del sistema.
// Se usa como body del request PUT /api/usuarios/{id} (endpoint de Administrador).
// Corresponde al método ActualizarAsync en IUsuarioService.
// Diferencias con UsuarioCreateDto:
//   - No incluye Password/ConfirmarPassword: el cambio de contraseña se hace en endpoint separado
//     (/reset-password para el admin, /cambiar-password para el propio usuario).
//   - No incluye Rol: el cambio de rol se hace en endpoint separado (/rol via IUsuarioRolService).
//   - No incluye EsActivo: activar/desactivar usuario se hace con DarDeBajaAsync/ReactivarAsync.
//   - Incluye EmailConfirmado: el admin puede marcar/desmarcar la confirmación del email.
// Este DTO sigue el principio de responsabilidad única (SRP): cada operación tiene su propio endpoint.
using System.ComponentModel.DataAnnotations;

namespace SSI.API.DTOs.Usuarios
{
    public class UsuarioUpdateDto
    {
        // Nombre de usuario para el login. El servicio valida que no lo use otro usuario.
        [Required(
            ErrorMessage =
                "El nombre de usuario es obligatorio.")]
        [StringLength(
            50,
            MinimumLength = 3,
            ErrorMessage =
                "El nombre de usuario debe tener entre 3 y 50 caracteres.")]
        public string UserName { get; set; } =
            string.Empty;

        // Correo electrónico. El servicio valida que no lo use otro usuario.
        [Required(
            ErrorMessage =
                "El correo electrónico es obligatorio.")]
        [EmailAddress(
            ErrorMessage =
                "El correo electrónico no es válido.")]
        [StringLength(
            256,
            ErrorMessage =
                "El correo no puede superar los 256 caracteres.")]
        public string Email { get; set; } =
            string.Empty;

        // Teléfono de contacto. Opcional (puede ser null para borrarlo).
        [StringLength(
            30,
            ErrorMessage =
                "El teléfono no puede superar los 30 caracteres.")]
        public string? PhoneNumber { get; set; }

        // Nombre de pila del usuario (campo extendido en ApplicationUser).
        [Required(
            ErrorMessage =
                "El nombre es obligatorio.")]
        [StringLength(
            50,
            ErrorMessage =
                "El nombre no puede superar los 50 caracteres.")]
        public string Nombre { get; set; } =
            string.Empty;

        // Apellido del usuario (campo extendido en ApplicationUser).
        [Required(
            ErrorMessage =
                "El apellido es obligatorio.")]
        [StringLength(
            50,
            ErrorMessage =
                "El apellido no puede superar los 50 caracteres.")]
        public string Apellido { get; set; } =
            string.Empty;

        // FK al Afiliado vinculado al usuario. Puede actualizarse para corregir un vínculo erróneo.
        // Null si el usuario no tiene (o ya no tendrá) un afiliado asociado.
        public int? IdAfiliado { get; set; }

        // FK al Prestador vinculado al usuario. Puede actualizarse para corregir un vínculo erróneo.
        // Null si el usuario no tiene (o ya no tendrá) un prestador asociado.
        public int? IdPrestador { get; set; }

        // Permite al admin marcar o desmarcar la confirmación del email del usuario.
        // Sin valor por defecto: el cliente debe enviar explícitamente el estado deseado.
        public bool EmailConfirmado { get; set; }
    }
}