// CONTRATO del servicio de Prestaciones médicas.
// Aplica las reglas de negocio del catálogo de prestaciones y las expone como DTOs.
// Implementado por: PrestacionService (carpeta Services/).
// Registrado en Program.cs con: AddScoped<IPrestacionService, PrestacionService>()
using SSI.API.DTOs.Common;
using SSI.API.DTOs.Prestaciones;

namespace SSI.API.Interfaces
{
    public interface IPrestacionService
    {
        // Lista prestaciones paginadas mapeadas a DTOs para el cliente.
        Task<PagedResponseDto<PrestacionDto>>
            ObtenerPaginadoAsync(
                int pagina,
                int tamanioPagina,
                string? buscar,
                bool incluirInactivas);

        // Obtiene una prestación por Id como DTO. Devuelve null si no existe.
        Task<PrestacionDto?> ObtenerPorIdAsync(int id);

        // Crea una prestación nueva validando que el código no esté duplicado.
        // Devuelve el DTO creado o un error de negocio.
        Task<(PrestacionDto? Prestacion, string? Error)>
            CrearAsync(PrestacionCreateDto dto);

        // Actualiza una prestación existente validando unicidad del código.
        Task<(PrestacionDto? Prestacion, string? Error)>
            ActualizarAsync(
                int id,
                PrestacionUpdateDto dto);

        // Aplica baja lógica a la prestación. No se puede usar en nuevas solicitudes si está inactiva.
        Task<(bool Exito, string? Error)>
            EliminarAsync(int id);
    }
}