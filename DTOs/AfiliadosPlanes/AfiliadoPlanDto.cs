// DTO de RESPUESTA de la asignación Afiliado-Plan.
// Se devuelve en GET /api/afiliados-planes y GET /api/afiliados-planes/{id}.
// Incluye datos enriquecidos de las entidades relacionadas (afiliado y plan) para que
// el frontend pueda mostrar nombres y códigos sin hacer requests adicionales.
namespace SSI.API.DTOs.AfiliadosPlanes
{
    public class AfiliadoPlanDto
    {
        // Clave primaria de la asignación (no del afiliado ni del plan).
        public int IdAfiliadoPlan { get; set; }

        // Id del afiliado (FK). Útil para navegar al detalle del afiliado desde el frontend.
        public int IdAfiliado { get; set; }

        // Número de afiliado legible (ej: "0001234567"). Dato desnormalizado para mostrar en grilla.
        public string NumeroAfiliado { get; set; } =
            string.Empty;

        // Nombre y apellido concatenados del afiliado. Dato desnormalizado para mostrar en grilla.
        public string NombreCompletoAfiliado { get; set; } =
            string.Empty;

        // Id del plan (FK). Útil para navegar al detalle del plan desde el frontend.
        public int IdPlan { get; set; }

        // Código del plan (ej: "BASICO"). Dato desnormalizado para mostrar en grilla.
        public string CodigoPlan { get; set; } =
            string.Empty;

        // Nombre descriptivo del plan (ej: "Plan Básico"). Dato desnormalizado.
        public string NombrePlan { get; set; } =
            string.Empty;

        // Fecha desde la que el plan está vigente para el afiliado.
        public DateTime FechaAlta { get; set; }

        // Fecha hasta la que el plan estuvo vigente. Null si sigue activo.
        public DateTime? FechaBaja { get; set; }

        // Indica si la asignación está activa.
        public bool EsActivo { get; set; }
    }
}
