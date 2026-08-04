// CONTRATO del servicio de la relación Prestador-Prestación.
// Gestiona la lógica de negocio de las habilitaciones: qué prestaciones puede ofrecer cada prestador.
// Valida que ambas entidades existan, estén activas y que no haya duplicados.
// Implementado por: PrestadorPrestacionService (carpeta Services/).
// Registrado en Program.cs con: AddScoped<IPrestadorPrestacionService, PrestadorPrestacionService>()
using SSI.API.DTOs.Common;
using SSI.API.DTOs.PrestadoresPrestaciones;

namespace SSI.API.Interfaces
{
    public interface IPrestadorPrestacionService
    {
        // Lista las habilitaciones paginadas, ya mapeadas a DTOs con datos enriquecidos (nombres, códigos).
        Task<
            PagedResponseDto<
                PrestadorPrestacionDto>>
            ObtenerPaginadoAsync(
                int pagina,
                int tamanioPagina,
                string? buscar,
                bool incluirInactivos);

        // Obtiene una habilitación por Id como DTO. Devuelve null si no existe.
        Task<PrestadorPrestacionDto?>
            ObtenerPorIdAsync(int id);

        // Crea una nueva habilitación. Valida existencia y estado activo de prestador y prestación,
        // y que la combinación no esté ya registrada.
        Task<(
            PrestadorPrestacionDto?
                PrestadorPrestacion,
            string? Error)>
            CrearAsync(
                PrestadorPrestacionCreateDto dto);

        // Actualiza una habilitación existente con las mismas validaciones del alta.
        Task<(
            PrestadorPrestacionDto?
                PrestadorPrestacion,
            string? Error)>
            ActualizarAsync(
                int id,
                PrestadorPrestacionUpdateDto dto);

        // Desactiva la habilitación (baja lógica). El prestador no podrá usar esa prestación en nuevas solicitudes.
        Task<(bool Exito, string? Error)>
            EliminarAsync(int id);
    }
}
