// CONTRATO del servicio de Planes de cobertura.
// Aplica la lógica de negocio del catálogo de planes: valida unicidad de código,
// controla vigencias, mapea a DTOs y delega al repositorio.
// Implementado por: PlanService (carpeta Services/).
// Registrado en Program.cs con: AddScoped<IPlanService, PlanService>()
using SSI.API.DTOs.Common;
using SSI.API.DTOs.Planes;

namespace SSI.API.Interfaces
{
    public interface IPlanService
    {
        // Lista planes paginados ya mapeados a DTOs para el cliente.
        Task<PagedResponseDto<PlanDto>>
            ObtenerPaginadoAsync(
                int pagina,
                int tamanioPagina,
                string? buscar,
                bool incluirInactivos);

        // Obtiene un plan por Id como DTO. Devuelve null si no existe.
        Task<PlanDto?> ObtenerPorIdAsync(int id);

        // Crea un nuevo plan de cobertura. Valida que el código no esté duplicado.
        // Devuelve el DTO creado o un mensaje de error de negocio.
        Task<(PlanDto? Plan, string? Error)>
            CrearAsync(PlanCreateDto dto);

        // Actualiza un plan existente. El id viene de la URL, los datos del body (DTO).
        // Valida unicidad del código excluyendo el propio plan.
        Task<(PlanDto? Plan, string? Error)>
            ActualizarAsync(
                int id,
                PlanUpdateDto dto);

        // Desactiva el plan (baja lógica). No se puede usar en nuevas autorizaciones si está inactivo.
        Task<(bool Exito, string? Error)>
            EliminarAsync(int id);
    }
}