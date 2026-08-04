// DTO de RESPUESTA del login exitoso.
// El frontend lo recibe y almacena el Token en localStorage/sessionStorage.
// A partir de aquí, cada request incluye el token en el header: Authorization: Bearer {Token}.
// El frontend usa Roles, IdAfiliado e IdPrestador para personalizar la interfaz según el rol del usuario.
namespace SSI.API.DTOs.Auth
{
    public class LoginResponseDto
    {
        // Token JWT firmado. El frontend lo envía en cada request subsiguiente para autenticarse.
        public string Token { get; set; } = string.Empty;

        // Fecha y hora exacta de expiración del token. El frontend puede usarla para renovar el token antes de que venza.
        public DateTime Expiration { get; set; }

        // Id único del usuario en Identity (GUID). Se usa en requests que requieren el id del usuario autenticado.
        public string UserId { get; set; } = string.Empty;

        // Nombre de usuario (username) del usuario autenticado.
        public string UserName { get; set; } = string.Empty;

        // Nombre completo (Nombre + Apellido) para mostrar en la UI (ej: "Bienvenido, Juan Pérez").
        public string NombreCompleto { get; set; } = string.Empty;

        // Lista de roles del usuario (ej: ["Administrador"] o ["Prestador"]).
        // El frontend usa los roles para mostrar/ocultar menús y secciones.
        public IList<string> Roles { get; set; } = new List<string>();

        // Id del afiliado vinculado al usuario. Solo tiene valor si el rol es "Afiliado".
        // El frontend lo usa para pre-filtrar las autorizaciones del afiliado autenticado.
        public int? IdAfiliado { get; set; }

        // Id del prestador vinculado al usuario. Solo tiene valor si el rol es "Prestador".
        // El frontend lo usa para pre-filtrar las autorizaciones del prestador autenticado.
        public int? IdPrestador { get; set; }
    }
}