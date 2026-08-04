// CONTRATO del servicio de Afiliados.
// Orquesta la lógica de negocio: valida unicidad de número de afiliado, convierte
// entre entidades (Model) y objetos de transferencia (DTOs), y delega la persistencia al repositorio.
// Implementado por: AfiliadoService (carpeta Services/).
// Registrado en Program.cs con: AddScoped<IAfiliadoService, AfiliadoService>()
using SSI.API.DTOs.Afiliados;
using SSI.API.DTOs.Common;

namespace SSI.API.Interfaces
{
    public interface IAfiliadoService
    {
        // Lista afiliados paginados. El servicio recibe los parámetros del controller y devuelve DTOs.
        Task<PagedResponseDto<AfiliadoDto>>
            ObtenerPaginadoAsync(
                int pagina,
                int tamanioPagina,
                string? buscar,
                bool incluirInactivos);

        // Obtiene un afiliado por Id ya transformado a DTO. Devuelve null si no existe.
        Task<AfiliadoDto?> ObtenerPorIdAsync(int id);

        // Crea un afiliado nuevo. Valida que el número de afiliado no esté duplicado.
        // Devuelve el DTO creado o un string con el error de negocio (ej: "Número ya existe").
        Task<(AfiliadoDto? Afiliado, string? Error)>
            CrearAsync(AfiliadoCreateDto dto);

        // Actualiza un afiliado. El id viene de la ruta HTTP, los nuevos datos vienen del body (DTO).
        // Devuelve el DTO actualizado o un error si no se encontró o hubo conflicto.
        Task<(AfiliadoDto? Afiliado, string? Error)>
            ActualizarAsync(
                int id,
                AfiliadoUpdateDto dto);

        // Aplica baja lógica al afiliado (EsActivo=false). No elimina el registro de la BD.
        // Devuelve éxito o un mensaje de error (ej: "Afiliado no encontrado").
        Task<(bool Exito, string? Error)>
            EliminarAsync(int id);
    }
}
