// CONTRATO del servicio principal de Usuarios del sistema.
// Gestiona el ciclo de vida de los usuarios: creación, actualización, baja, reactivación.
// Usa UserManager<ApplicationUser> de Identity internamente para operaciones seguras.
// El flag solicitanteEsAdministrador controla qué campos puede modificar el usuario vs el Admin.
// Implementado por: UsuarioService (carpeta Services/).
// Registrado en Program.cs con: AddScoped<IUsuarioService, UsuarioService>()
using SSI.API.DTOs.Common;
using SSI.API.DTOs.Usuarios;

namespace SSI.API.Interfaces
{
    public interface IUsuarioService
    {
        // Lista usuarios paginados y filtrados por búsqueda, rol y estado, mapeados a DTOs resumen.
        Task<PagedResponseDto<UsuarioDto>>
            ObtenerPaginadoAsync(
                int pagina,
                int tamanioPagina,
                string? buscar,
                string? rol,
                bool incluirInactivos);

        // Obtiene el detalle completo de un usuario (incluye roles, vínculos a afiliado/prestador).
        // El Id de usuario en Identity es un GUID string, no un int.
        Task<UsuarioDetalleDto?>
            ObtenerPorIdAsync(
                string id);

        // Crea un nuevo usuario con su contraseña y rol. Usa UserManager para hashear la contraseña.
        // solicitanteEsAdministrador: si es Admin puede crear cualquier rol; si no, tiene restricciones.
        Task<UsuarioDetalleDto>
            CrearAsync(
                UsuarioCreateDto dto,
                bool solicitanteEsAdministrador);

        // Actualiza los datos del perfil de un usuario. Un usuario puede editar su propio perfil;
        // un Admin puede editar el de cualquier usuario con mayores privilegios.
        Task<UsuarioDetalleDto>
            ActualizarAsync(
                string id,
                UsuarioUpdateDto dto,
                bool solicitanteEsAdministrador);

        // Aplica baja lógica al usuario (EsActivo=false, FechaBaja=now). No lo elimina de Identity.
        // idUsuarioSolicitante: para validar que no se da de baja a sí mismo.
        Task DarDeBajaAsync(
            string id,
            string idUsuarioSolicitante,
            bool solicitanteEsAdministrador);

        // Reactiva un usuario previamente dado de baja. Solo un Administrador puede hacerlo.
        // Limpia la FechaBaja y vuelve a poner EsActivo=true.
        Task<UsuarioDetalleDto>
            ReactivarAsync(
                string id,
                bool solicitanteEsAdministrador);
    }
}