// DTO de CREACIÓN de una Solicitud de Autorización.
// Es el DTO principal que usa el PRESTADOR para pedir autorización de prestaciones médicas.
// Se usa como body del request POST /api/autorizaciones.
// Una solicitud puede incluir múltiples prestaciones (lista Prestaciones),
// y el sistema genera una autorización independiente por cada una.
using System.ComponentModel.DataAnnotations;

namespace SSI.API.DTOs.Autorizaciones
{
    public class AutorizacionSolicitudCreateDto
    {
        // Id del afiliado para quien se solicita la autorización.
        // El servicio valida que exista y esté activo.
        [Range(
            1,
            int.MaxValue,
            ErrorMessage =
                "Debe seleccionar un afiliado válido.")]
        public int IdAfiliado { get; set; }

        // Id del prestador que realiza la solicitud.
        // El servicio valida que el prestador del JWT coincida con este Id (si el solicitante es Prestador).
        [Range(
            1,
            int.MaxValue,
            ErrorMessage =
                "Debe seleccionar un prestador válido.")]
        public int IdPrestador { get; set; }

        // Institución donde se realizará la prestación. Opcional (puede ser en consultorio).
        // Si se indica, el servicio valida que el prestador esté habilitado en esa institución.
        public int? IdInstitucion { get; set; }

        // Diagnóstico CIE-10 opcional al momento de la solicitud.
        // Puede agregarse o modificarse luego al responder un requerimiento.
        public int? IdCie10 { get; set; }

        // Descripción clínica de por qué se solicita la autorización. Máximo 1000 caracteres.
        public string? DetalleSolicitud { get; set; }

        // Observaciones adicionales del prestador. Máximo 500 caracteres.
        public string? Observaciones { get; set; }

        // Indica si la solicitud es urgente (prioridad en la revisión del auditor).
        public bool EsUrgente { get; set; }

        // Lista de prestaciones a autorizar. Mínimo 1 ítem obligatorio.
        // Cada ítem genera una autorización independiente en la BD.
        [Required(
            ErrorMessage =
                "Debe ingresar al menos una prestación.")]
        [MinLength(
            1,
            ErrorMessage =
                "Debe ingresar al menos una prestación.")]
        public List<AutorizacionItemCreateDto>
            Prestaciones
        { get; set; } = new();
    }
}
