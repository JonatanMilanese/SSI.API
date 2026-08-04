// CONTRATO del servicio de Instituciones.
// Gestiona la lógica de negocio del CRUD de instituciones médicas.
// Implementado por: InstitucionService (carpeta Services/).
// Registrado en Program.cs con: AddScoped<IInstitucionService, InstitucionService>()
using SSI.API.DTOs.Common;
using SSI.API.DTOs.Instituciones;

namespace SSI.API.Interfaces
{
    public interface IInstitucionService
    {
        // Lista instituciones paginadas y filtradas, ya mapeadas a DTOs para el cliente.
        Task<PagedResponseDto<InstitucionDto>>
            ObtenerPaginadoAsync(
                int pagina,
                int tamanioPagina,
                string? buscar,
                bool incluirInactivas);

        // Obtiene una institución por Id como DTO. Devuelve null si no existe.
        Task<InstitucionDto?> ObtenerPorIdAsync(int id);

        // Crea una nueva institución validando unicidad del código.
        // Devuelve el DTO creado o un error si el código ya está en uso.
        Task<(InstitucionDto? Institucion, string? Error)>
            CrearAsync(InstitucionCreateDto dto);

        // Actualiza una institución existente. Valida unicidad del código excluyendo el propio registro.
        Task<(InstitucionDto? Institucion, string? Error)>
            ActualizarAsync(
                int id,
                InstitucionUpdateDto dto);

        // Aplica baja lógica a la institución (desactiva sin eliminar).
        Task<(bool Exito, string? Error)>
            EliminarAsync(int id);
    }
}