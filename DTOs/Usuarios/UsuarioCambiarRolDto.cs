// DTO para cambiar el ROL de un usuario existente.
// Se usa como body del request PUT /api/usuarios/{id}/rol (endpoint exclusivo de Administrador).
// Corresponde al método CambiarRolAsync en IUsuarioRolService.
// El sistema maneja cuatro roles: Administrador, Auditor, Prestador, Afiliado.
// Regla de negocio:
//   - Si el nuevo rol es "Prestador", se debe enviar IdPrestador para vincular el usuario al prestador.
//   - Si el nuevo rol es "Afiliado", se debe enviar IdAfiliado para vincular el usuario al afiliado.
//   - Si el rol es "Administrador" o "Auditor", IdAfiliado e IdPrestador deben ser null.
// El servicio se encarga de remover el rol anterior de Identity y asignar el nuevo.
using System.ComponentModel.DataAnnotations;

namespace SSI.API.DTOs.Usuarios
{
    public class UsuarioCambiarRolDto
    {
        // Nombre del nuevo rol. Valores válidos: "Administrador", "Auditor", "Prestador", "Afiliado".
        // El servicio valida que sea un rol existente en el sistema.
        [Required(
            ErrorMessage = "El rol es obligatorio.")]
        public string Rol { get; set; } =
            string.Empty;

        // FK al Afiliado a vincular. Solo requerido si Rol = "Afiliado". Null en los demás roles.
        // Permite que el usuario acceda al sistema con identidad de afiliado (ver sus propias autorizaciones).
        public int? IdAfiliado { get; set; }

        // FK al Prestador a vincular. Solo requerido si Rol = "Prestador". Null en los demás roles.
        // Permite que el usuario opere como prestador (crear solicitudes de autorización).
        public int? IdPrestador { get; set; }
    }
}
