// CONTRATO del servicio de Prestadores.
// Aplica las reglas de negocio del CRUD de prestadores: valida unicidad de código,
// mapea entidades a DTOs y delega la persistencia al repositorio.
// Implementado por: PrestadorService (carpeta Services/).
// Registrado en Program.cs con: AddScoped<IPrestadorService, PrestadorService>()
using SSI.API.DTOs.Common;
using SSI.API.DTOs.Prestadores;

namespace SSI.API.Interfaces
{
    public interface IPrestadorService
    {
        // Lista prestadores paginados y filtrados, ya mapeados a DTOs.
        Task<PagedResponseDto<PrestadorDto>>
            ObtenerPaginadoAsync(
                int pagina,
                int tamanioPagina,
                string? buscar,
                bool incluirInactivos);

        // Obtiene un prestador por Id como DTO. Devuelve null si no existe.
        Task<PrestadorDto?> ObtenerPorIdAsync(int id);

        // Crea un nuevo prestador validando unicidad del código.
        // Devuelve el DTO creado o un mensaje de error de negocio.
        Task<(PrestadorDto? Prestador, string? Error)>
            CrearAsync(PrestadorCreateDto dto);

        // Actualiza un prestador existente. El id viene de la URL, los datos del body (DTO).
        Task<(PrestadorDto? Prestador, string? Error)>
            ActualizarAsync(
                int id,
                PrestadorUpdateDto dto);

        // Aplica baja lógica al prestador (no puede crear nuevas autorizaciones si está inactivo).
        Task<(bool Exito, string? Error)>
            EliminarAsync(int id);
    }
}