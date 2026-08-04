// DTO de RESPUESTA de un Plan de cobertura.
// Se devuelve en GET /api/planes y GET /api/planes/{id}.
// También aparece referenciado (con datos desnormalizados) en AfiliadoPlanDto y AutorizacionDto.
namespace SSI.API.DTOs.Planes
{
    public class PlanDto
    {
        // Clave primaria del plan en la BD.
        public int IdPlan { get; set; }

        // Código único del plan (ej: "BASICO").
        public string Codigo { get; set; } = string.Empty;

        // Nombre descriptivo del plan (ej: "Plan Básico").
        public string Nombre { get; set; } = string.Empty;

        // Descripción detallada de los beneficios del plan.
        public string Descripcion { get; set; } = string.Empty;

        // Indica si el plan está activo (disponible para asignar a afiliados).
        public bool EsActivo { get; set; }

        // Fecha desde la que el plan está vigente. Null si no tiene fecha de inicio fija.
        public DateTime? FechaVigenciaDesde { get; set; }

        // Fecha hasta la que el plan estará vigente. Null si no tiene fecha de vencimiento.
        public DateTime? FechaVigenciaHasta { get; set; }

        // Porcentaje del costo que paga el afiliado al usar una prestación cubierta por este plan.
        public int PorcentajeCoseguroAfiliado { get; set; }
    }
}