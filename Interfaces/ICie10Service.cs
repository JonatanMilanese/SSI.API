// CONTRATO del servicio de CIE-10.
// Aplica las reglas de negocio del catálogo de diagnósticos: validar unicidad de código,
// mapear entidades a DTOs y delegar la persistencia al repositorio.
// Implementado por: Cie10Service (carpeta Services/).
// Registrado en Program.cs con: AddScoped<ICie10Service, Cie10Service>()
using SSI.API.DTOs.Cie10;
using SSI.API.DTOs.Common;

namespace SSI.API.Interfaces
{
    public interface ICie10Service
    {
        // Devuelve una página de CIE-10 ya mapeados a DTOs para el frontend.
        Task<PagedResponseDto<Cie10Dto>>
            ObtenerPaginadoAsync(
                int pagina,
                int tamanioPagina,
                string? buscar,
                bool incluirInactivos);

        // Obtiene un CIE-10 por Id como DTO. Devuelve null si no existe.
        Task<Cie10Dto?> ObtenerPorIdAsync(int id);

        // Crea un nuevo código CIE-10 validando que el código no esté duplicado.
        // Devuelve el DTO creado o un mensaje de error de negocio.
        Task<(Cie10Dto? Cie10, string? Error)>
            CrearAsync(Cie10CreateDto dto);

        // Actualiza un CIE-10 existente. Valida unicidad del código excluyendo el propio registro.
        // Devuelve el DTO actualizado o un error.
        Task<(Cie10Dto? Cie10, string? Error)>
            ActualizarAsync(
                int id,
                Cie10UpdateDto dto);

        // Desactiva un CIE-10 (baja lógica). No se puede eliminar si tiene diagnósticos asociados.
        Task<(bool Exito, string? Error)>
            EliminarAsync(int id);
    }
}
