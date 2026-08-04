// DTO GENÉRICO para respuestas paginadas.
// Se usa en TODOS los endpoints de listado del sistema (afiliados, prestadores, autorizaciones, etc).
// Es genérico con <T>: PagedResponseDto<AfiliadoDto>, PagedResponseDto<AutorizacionResumenDto>, etc.
// El frontend usa estos datos para renderizar la grilla con navegación entre páginas.
// Patrón de uso: el frontend envía ?pagina=1&tamanioPagina=10 y recibe este DTO como respuesta.
namespace SSI.API.DTOs.Common
{
    public class PagedResponseDto<T>
    {
        // Lista de ítems de la página actual. El tipo T varía según la entidad consultada.
        public List<T> Items { get; set; } = new();

        // Número de la página actual (base 1, no base 0). Ej: 1 = primera página.
        public int PaginaActual { get; set; }

        // Cantidad de registros por página solicitada. Ej: 10, 20, 50.
        public int TamanioPagina { get; set; }

        // Total de registros en la BD que coinciden con los filtros aplicados (sin paginar).
        // El frontend lo usa para calcular cuántas páginas hay en total.
        public int TotalRegistros { get; set; }

        // Total de páginas = ceil(TotalRegistros / TamanioPagina). Calculado por el servicio.
        public int TotalPaginas { get; set; }

        // Propiedad calculada: true si existe una página anterior (PaginaActual > 1).
        // El frontend la usa para habilitar/deshabilitar el botón "Anterior".
        public bool TienePaginaAnterior => PaginaActual > 1;

        // Propiedad calculada: true si existe una página siguiente.
        // El frontend la usa para habilitar/deshabilitar el botón "Siguiente".
        public bool TienePaginaSiguiente =>
            PaginaActual < TotalPaginas;
    }
}