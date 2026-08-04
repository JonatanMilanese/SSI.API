// DTO para que el AUDITOR RECHACE una autorización.
// Se usa como body del request PUT /api/autorizaciones/{id}/rechazar.
// A diferencia de AutorizacionAutorizarDto, aquí la observación es OBLIGATORIA:
// el auditor siempre debe indicar el motivo del rechazo para informar al prestador/afiliado.
using System.ComponentModel.DataAnnotations;

namespace SSI.API.DTOs.Autorizaciones
{
    public class AutorizacionRechazarDto
    {
        // Motivo del rechazo. Es obligatorio y tiene máximo 1000 caracteres.
        // Ej: "Prestación no cubierta por el plan del afiliado",
        //     "No se cumple el tope de prestaciones anuales".
        [Required(
            ErrorMessage =
                "Debe indicar el motivo del rechazo.")]
        [StringLength(
            1000,
            ErrorMessage =
                "El motivo del rechazo no puede superar los 1000 caracteres.")]
        public string ObservacionAuditor { get; set; } =
            string.Empty;
    }
}
