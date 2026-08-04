// DTO de CREACIÓN de un Plan de cobertura médica.
// Se usa como body del request POST /api/planes.
// Un plan define las condiciones de cobertura de la obra social para sus afiliados.
using System.ComponentModel.DataAnnotations;

namespace SSI.API.DTOs.Planes
{
    public class PlanCreateDto
    {
        // Código único del plan (ej: "BASICO", "SUPER"). Máximo 20 caracteres.
        [Required(ErrorMessage = "El código es obligatorio.")]
        [StringLength(20)]
        public string Codigo { get; set; } = string.Empty;

        // Nombre descriptivo del plan (ej: "Plan Básico", "Plan Súper"). Máximo 100 caracteres.
        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [StringLength(100)]
        public string Nombre { get; set; } = string.Empty;

        // Descripción detallada de las coberturas y beneficios del plan. Máximo 250 caracteres.
        [Required(ErrorMessage = "La descripción es obligatoria.")]
        [StringLength(250)]
        public string Descripcion { get; set; } = string.Empty;

        // Si el plan está activo al darlo de alta. Por defecto true.
        public bool EsActivo { get; set; } = true;

        // Fecha desde la cual el plan está vigente. Opcional; puede activarse en el futuro.
        public DateTime? FechaVigenciaDesde { get; set; }

        // Fecha hasta la cual el plan estará vigente. Opcional; null = sin fecha de vencimiento.
        public DateTime? FechaVigenciaHasta { get; set; }

        // Porcentaje del costo de cada prestación que paga el afiliado (coseguro).
        // Ej: 20 = el afiliado paga el 20%, la obra social cubre el 80%.
        // Debe estar entre 0 y 100.
        [Range(
            0,
            100,
            ErrorMessage =
                "El porcentaje debe estar entre 0 y 100.")]
        public int PorcentajeCoseguroAfiliado { get; set; }
    }
}