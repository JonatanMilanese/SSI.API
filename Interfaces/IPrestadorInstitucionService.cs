// CONTRATO del servicio de la relación Prestador-Institución.
// Gestiona la lógica de negocio del CRUD de habilitaciones de prestadores en instituciones.
// Valida que ambas entidades existan, estén activas y que la relación no esté duplicada.
// Implementado por: PrestadorInstitucionService (carpeta Services/).
// Registrado en Program.cs con: AddScoped<IPrestadorInstitucionService, PrestadorInstitucionService>()
using SSI.API.DTOs.Common;
using SSI.API.DTOs.PrestadoresInstituciones;

namespace SSI.API.Interfaces
{
    public interface IPrestadorInstitucionService
    {
        // Lista las habilitaciones prestador-institución paginadas, como DTOs.
        Task<
            PagedResponseDto<
                PrestadorInstitucionDto>>
            ObtenerPaginadoAsync(
                int pagina,
                int tamanioPagina,
                string? buscar,
                bool incluirInactivos);

        // Obtiene una habilitación por Id como DTO. Devuelve null si no existe.
        Task<PrestadorInstitucionDto?>
            ObtenerPorIdAsync(int id);

        // Crea una nueva habilitación. Valida que ambas entidades existan, estén activas
        // y que la combinación prestador+institución no esté duplicada.
        Task<(
            PrestadorInstitucionDto?
                PrestadorInstitucion,
            string? Error)>
            CrearAsync(
                PrestadorInstitucionCreateDto dto);

        // Actualiza una habilitación existente, validando las mismas reglas que el alta.
        Task<(
            PrestadorInstitucionDto?
                PrestadorInstitucion,
            string? Error)>
            ActualizarAsync(
                int id,
                PrestadorInstitucionUpdateDto dto);

        // Desactiva la habilitación (baja lógica). El prestador deja de estar habilitado en esa institución.
        Task<(bool Exito, string? Error)>
            EliminarAsync(int id);
    }
}
