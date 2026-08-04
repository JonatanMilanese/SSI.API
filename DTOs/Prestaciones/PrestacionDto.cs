// DTO de RESPUESTA de una Prestación médica.
// Se devuelve en GET /api/prestaciones y GET /api/prestaciones/{id}.
// También referenciado (desnormalizado) en AutorizacionDto y PrestadorPrestacionDto.
namespace SSI.API.DTOs.Prestaciones
{
    public class PrestacionDto
    {
        // Clave primaria de la prestación en la BD.
        public int IdPrestacion { get; set; }

        // Código único de la prestación (ej: "CONSULT-CARD").
        public string Codigo { get; set; } = string.Empty;

        // Descripción legible de la prestación.
        public string Descripcion { get; set; } = string.Empty;

        // Tipo o categoría de la prestación (ej: "Consulta", "Práctica").
        public string Tipo { get; set; } = string.Empty;

        // Límite anual de usos por afiliado. 0 = sin límite.
        public int TopeAnual { get; set; }

        // Importe base de la prestación para cálculo de coseguros.
        public decimal ImporteBase { get; set; }

        // Indica si se requiere presupuesto del prestador al solicitar esta prestación.
        public bool EsPorPresupuesto { get; set; }

        // Indica si la prestación está activa para nuevas solicitudes de autorización.
        public bool EsActivo { get; set; }
    }
}