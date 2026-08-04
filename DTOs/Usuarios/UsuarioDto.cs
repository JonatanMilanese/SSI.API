// DTO de RESPUESTA resumida de un Usuario del sistema.
// Se devuelve en GET /api/usuarios (listado paginado de todos los usuarios).
// Es la versión simplificada de UsuarioDetalleDto para grillas y listados:
//   - Rol es un string único (el primer rol del usuario), no una lista.
//   - No incluye campos avanzados de Identity (TelefonoConfirmado, DosFactoresHabilitado,
//     BloqueoHabilitado, FechaFinBloqueo) que solo interesan en la vista de detalle.
// Incluye datos desnormalizados del afiliado o prestador vinculado para mostrar en la grilla
// sin necesidad de llamadas adicionales.
namespace SSI.API.DTOs.Usuarios
{
    public class UsuarioDto
    {
        // Identificador único del usuario en Identity (GUID en formato string).
        public string Id { get; set; } =
            string.Empty;

        // Nombre de usuario para el login.
        public string UserName { get; set; } =
            string.Empty;

        // Correo electrónico del usuario.
        public string Email { get; set; } =
            string.Empty;

        // Nombre de pila del usuario (campo extendido en ApplicationUser).
        public string Nombre { get; set; } =
            string.Empty;

        // Apellido del usuario (campo extendido en ApplicationUser).
        public string Apellido { get; set; } =
            string.Empty;

        // Nombre completo calculado (Nombre + " " + Apellido). Generado por el servicio al mapear.
        public string NombreCompleto { get; set; } =
            string.Empty;

        // Rol principal del usuario como string único (simplificación de la lista de roles de Identity).
        // En este sistema cada usuario tiene exactamente un rol activo.
        public string Rol { get; set; } =
            string.Empty;

        // FK al Afiliado vinculado. Null si el usuario no tiene rol Afiliado.
        public int? IdAfiliado { get; set; }

        // Número de afiliado (desnormalizado). Null si no hay afiliado vinculado.
        public string? NumeroAfiliado { get; set; }

        // Nombre completo del afiliado vinculado (desnormalizado). Null si no aplica.
        public string? NombreAfiliado { get; set; }

        // FK al Prestador vinculado. Null si el usuario no tiene rol Prestador.
        public int? IdPrestador { get; set; }

        // Código del prestador (desnormalizado). Null si no hay prestador vinculado.
        public string? CodigoPrestador { get; set; }

        // Nombre del prestador (desnormalizado). Null si no aplica.
        public string? NombrePrestador { get; set; }

        // Indica si el email del usuario fue confirmado.
        public bool EmailConfirmado { get; set; }

        // Indica si el usuario está activo. Un usuario inactivo no puede hacer login.
        public bool EsActivo { get; set; }

        // Fecha en que el usuario fue dado de alta en el sistema.
        public DateTime FechaAlta { get; set; }

        // Fecha de baja lógica. Null si el usuario está activo.
        public DateTime? FechaBaja { get; set; }
    }
}
