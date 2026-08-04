// CONTRATO del servicio de asignaciones Afiliado-Plan.
// El servicio es la capa de lógica de negocio: valida reglas, llama al repositorio y mapea entidades a DTOs.
// Los controllers no llaman al repositorio directamente; siempre pasan por el servicio.
// Implementado por: AfiliadoPlanService (carpeta Services/).
// Registrado en Program.cs con: AddScoped<IAfiliadoPlanService, AfiliadoPlanService>()
using SSI.API.DTOs.AfiliadosPlanes;
using SSI.API.DTOs.Common;

namespace SSI.API.Interfaces
{
    public interface IAfiliadoPlanService
    {
        // Devuelve una página de asignaciones ya mapeadas a DTOs (listos para enviar al cliente).
        // PagedResponseDto incluye items, total, página actual y total de páginas.
        Task<PagedResponseDto<AfiliadoPlanDto>>
            ObtenerPaginadoAsync(
                int pagina,
                int tamanioPagina,
                string? buscar,
                bool incluirInactivos);

        // Busca una asignación por Id y la devuelve como DTO. Devuelve null si no existe.
        Task<AfiliadoPlanDto?>
            ObtenerPorIdAsync(int id);

        // Crea una nueva asignación afiliado-plan validando que ambos existan y estén activos.
        // Devuelve tupla: el DTO creado (si fue exitoso) o un mensaje de error descriptivo.
        Task<(
            AfiliadoPlanDto? AfiliadoPlan,
            string? Error)>
            CrearAsync(
                AfiliadoPlanCreateDto dto);

        // Actualiza una asignación existente. Recibe el Id en la URL y los nuevos datos en el body (DTO).
        // Devuelve tupla: el DTO actualizado o un mensaje de error si la validación falla.
        Task<(
            AfiliadoPlanDto? AfiliadoPlan,
            string? Error)>
            ActualizarAsync(
                int id,
                AfiliadoPlanUpdateDto dto);

        // Realiza la baja lógica de una asignación.
        // Devuelve tupla: flag de éxito y mensaje de error si no se pudo realizar.
        Task<(bool Exito, string? Error)>
            EliminarAsync(int id);
    }
}
