// DTO de RESPUESTA de un código CIE-10.
// Se devuelve en GET /api/cie10 y GET /api/cie10/{id}.
// También se usa como referencia en AutorizacionDto y AutorizacionRequerimientoDto.
namespace SSI.API.DTOs.Cie10
{
    public class Cie10Dto
    {
        // Clave primaria del registro CIE-10 en la BD.
        public int IdCie10 { get; set; }

        // Código alfanumérico único (ej: "J06.9").
        public string Codigo { get; set; } = string.Empty;

        // Descripción legible del diagnóstico.
        public string Descripcion { get; set; } = string.Empty;

        // Capítulo o categoría. Puede ser null si no fue asignado al crearlo.
        public string? Capitulo { get; set; }

        // Indica si el código CIE-10 está disponible para usarse en nuevas autorizaciones/requerimientos.
        public bool EsActivo { get; set; }
    }
}