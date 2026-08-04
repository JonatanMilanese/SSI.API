// DTO para que el AUDITOR cambie el plan aplicado a una autorización.
// Se usa como body del request PUT /api/autorizaciones/{id}/cambiar-plan.
// El auditor puede necesitar cambiar el plan cuando el sistema eligió automáticamente uno
// que no es el más beneficioso para el afiliado en ese contexto clínico particular.
using System.ComponentModel.DataAnnotations;

namespace SSI.API.DTOs.Autorizaciones
{
    public class AutorizacionCambiarPlanDto
    {
        // Id del nuevo plan que se aplicará a la autorización.
        // El servicio valida que el plan exista, esté activo y sea del afiliado de la autorización.
        [Range(
            1,
            int.MaxValue,
            ErrorMessage =
                "Debe seleccionar un plan válido.")]
        public int IdPlan { get; set; }

        // Observación opcional del auditor explicando por qué cambió el plan.
        // Máximo 1000 caracteres.
        [StringLength(
            1000,
            ErrorMessage =
                "La observación del auditor no puede superar los 1000 caracteres.")]
        public string? ObservacionAuditor { get; set; }
    }
}
