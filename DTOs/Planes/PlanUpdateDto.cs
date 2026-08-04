// DTO de ACTUALIZACIÓN de un Plan de cobertura.
// Se usa como body del request PUT /api/planes/{id}.
// Igual que PlanCreateDto pero EsActivo no tiene valor por defecto (el cliente envía el estado actual).
using System.ComponentModel.DataAnnotations;

namespace SSI.API.DTOs.Planes
{
    public class PlanUpdateDto
    {
        // Código único del plan. El servicio valida que no lo use otro plan.
        [Required(ErrorMessage = "El código es obligatorio.")]
        [StringLength(20)]
        public string Codigo { get; set; } = string.Empty;

        // Nombre descriptivo del plan. Máximo 100 caracteres.
        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [StringLength(100)]
        public string Nombre { get; set; } = string.Empty;

        // Descripción detallada de los beneficios. Máximo 250 caracteres.
        [Required(ErrorMessage = "La descripción es obligatoria.")]
        [StringLength(250)]
        public string Descripcion { get; set; } = string.Empty;

        // Estado activo/inactivo. Permite desactivar el plan vía update sin llamar a DELETE.
        public bool EsActivo { get; set; }

        // Fecha desde la que el plan está vigente. Opcional.
        public DateTime? FechaVigenciaDesde { get; set; }

        // Fecha de vencimiento del plan. Opcional.
        public DateTime? FechaVigenciaHasta { get; set; }

        // Porcentaje de coseguro del afiliado. Debe estar entre 0 y 100.
        [Range(
            0,
            100,
            ErrorMessage =
                "El porcentaje debe estar entre 0 y 100.")]
        public int PorcentajeCoseguroAfiliado { get; set; }
    }
}