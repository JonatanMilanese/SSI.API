// DTO de RESPUESTA DETALLADA de un Usuario del sistema.
// Se devuelve en GET /api/usuarios/{id} (vista completa del usuario para el panel de administración).
// Diferencia con UsuarioDto:
//   - UsuarioDto: listado general (Roles como string único, menos campos de Identity).
//   - UsuarioDetalleDto: detalle completo, incluye todos los campos de Identity (TelefonoConfirmado,
//     DosFactoresHabilitado, BloqueoHabilitado, FechaFinBloqueo) y Roles como lista (un usuario
//     podría tener más de un rol, aunque la lógica del sistema generalmente asigna solo uno).
// Combina datos de ApplicationUser (Identity) con datos desnormalizados del afiliado o prestador vinculado.
namespace SSI.API.DTOs.Usuarios
{
    public class UsuarioDetalleDto
    {
        // Identificador único del usuario en Identity. Es un GUID en formato string (ej: "a1b2c3d4-...").
        // Tipo string porque IdentityUser<string> usa string como tipo de clave primaria.
        public string Id { get; set; } =
            string.Empty;

        // Nombre de usuario para el login (campo de Identity).
        public string UserName { get; set; } =
            string.Empty;

        // Correo electrónico del usuario (campo de Identity).
        public string Email { get; set; } =
            string.Empty;

        // Teléfono de contacto (campo de Identity). Null si no fue registrado.
        public string? PhoneNumber { get; set; }

        // Nombre de pila (campo extendido en ApplicationUser).
        public string Nombre { get; set; } =
            string.Empty;

        // Apellido (campo extendido en ApplicationUser).
        public string Apellido { get; set; } =
            string.Empty;

        // Nombre completo calculado (Nombre + " " + Apellido). Generado por el servicio al mapear.
        public string NombreCompleto { get; set; } =
            string.Empty;

        // Lista de roles asignados al usuario en Identity (tabla AspNetUserRoles).
        // Generalmente tiene un solo elemento, pero el modelo de Identity soporta múltiples roles.
        public List<string> Roles { get; set; } =
            new();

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

        // Indica si el email fue confirmado. En este sistema, se confirma automáticamente al crear
        // (EmailConfirmado=true en UsuarioCreateDto) porque el admin crea la cuenta.
        public bool EmailConfirmado { get; set; }

        // Indica si el teléfono fue confirmado via Identity (flujo de confirmación por SMS/token).
        public bool TelefonoConfirmado { get; set; }

        // Indica si la autenticación de dos factores (2FA) está habilitada para este usuario.
        public bool DosFactoresHabilitado { get; set; }

        // Indica si el mecanismo de bloqueo de cuenta está habilitado (lockout de Identity).
        // Identity puede bloquear la cuenta tras N intentos fallidos de login.
        public bool BloqueoHabilitado { get; set; }

        // Fecha hasta la que el usuario está bloqueado. Null si no está bloqueado actualmente.
        // Es DateTimeOffset (con zona horaria) porque así lo almacena Identity internamente.
        public DateTimeOffset? FechaFinBloqueo { get; set; }

        // Estado activo/inactivo del usuario en el sistema (campo extendido en ApplicationUser).
        // Un usuario inactivo no puede hacer login aunque las credenciales sean correctas.
        public bool EsActivo { get; set; }

        // Fecha en que el usuario fue dado de alta en el sistema (campo extendido en ApplicationUser).
        public DateTime FechaAlta { get; set; }

        // Fecha de baja lógica. Null si el usuario está activo (campo extendido en ApplicationUser).
        public DateTime? FechaBaja { get; set; }
    }
}
