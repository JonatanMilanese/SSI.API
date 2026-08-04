// DTO para que el PRESTADOR RESPONDA un requerimiento del auditor.
// Se usa como body del request PUT /api/autorizacion-requerimientos/{id}/responder.
// Al enviarlo, el estado del requerimiento pasa a "Respondido" y la autorización
// puede volver a estado "Pendiente" para que el auditor la revise nuevamente.
using System.ComponentModel.DataAnnotations;

namespace SSI.API.DTOs.AutorizacionRequerimientos
{
    public class AutorizacionRequerimientoRespuestaDto
    {
        // Respuesta clínica del prestador explicando el caso (ej: "Paciente con antecedente de...").
        // Es obligatoria y tiene un máximo de 2000 caracteres para permitir descripciones detalladas.
        [Required(
            ErrorMessage =
                "La respuesta clínica es obligatoria.")]
        [StringLength(
            2000,
            ErrorMessage =
                "La respuesta clínica no puede superar los 2000 caracteres.")]
        public string RespuestaClinica { get; set; } =
            string.Empty;

        // Diagnóstico CIE-10 que el prestador adjunta con la respuesta clínica.
        // Es obligatorio (debe ser mayor a 0). El servicio valida que el código exista y esté activo.
        [Range(
            1,
            int.MaxValue,
            ErrorMessage =
                "Debe seleccionar un diagnóstico CIE10 válido.")]
        public int IdCie10 { get; set; }
    }
}
