// DTO de CREACIÓN de la asignación Afiliado-Plan.
// Se usa como body del request POST /api/afiliados-planes.
// Registra que un afiliado comienza a estar cubierto por un plan de la obra social.
// [Range(1, int.MaxValue)] valida que los Ids sean mayores a 0 (no se puede enviar 0 o negativo).
using System.ComponentModel.DataAnnotations;

namespace SSI.API.DTOs.AfiliadosPlanes
{
    public class AfiliadoPlanCreateDto
    {
        // Id del afiliado al que se le asigna el plan. Debe ser mayor a 0 (FK válida).
        [Range(
            1,
            int.MaxValue,
            ErrorMessage =
                "Debe seleccionar un afiliado válido.")]
        public int IdAfiliado { get; set; }

        // Id del plan que se le asigna al afiliado. Debe ser mayor a 0 (FK válida).
        [Range(
            1,
            int.MaxValue,
            ErrorMessage =
                "Debe seleccionar un plan válido.")]
        public int IdPlan { get; set; }

        // Fecha desde la que el plan está vigente para el afiliado. Si null, se usa la fecha actual.
        public DateTime? FechaAlta { get; set; }

        // Fecha hasta la que el plan estará vigente. Null = sin fecha de fin (plan indefinido).
        public DateTime? FechaBaja { get; set; }

        // Si la asignación está activa al crearse. Por defecto true.
        public bool EsActivo { get; set; } = true;
    }
}
