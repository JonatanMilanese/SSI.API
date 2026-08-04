// DTO para ANULAR una autorización existente.
// Se usa como body del request PUT /api/autorizaciones/{id}/anular.
// La anulación la puede hacer el Prestador (de sus propias solicitudes en estado Pendiente)
// o el Auditor/Admin (de cualquier autorización). El motivo es obligatorio para trazabilidad.
using System.ComponentModel.DataAnnotations;

namespace SSI.API.DTOs.Autorizaciones
{
    public class AutorizacionAnularDto
    {
        // Motivo por el cual se anula la autorización. Obligatorio para mantener auditoría.
        // Ej: "Prestación ya no requerida por el afiliado", "Error en la solicitud original".
        // Máximo 500 caracteres.
        [Required(
            ErrorMessage =
                "Debe indicar el motivo de la anulación.")]
        [StringLength(
            500,
            ErrorMessage =
                "El motivo de la anulación no puede superar los 500 caracteres.")]
        public string Motivo { get; set; } =
            string.Empty;
    }
}
