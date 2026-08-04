// DTO para que el AUDITOR APRUEBE manualmente una autorización.
// Se usa como body del request PUT /api/autorizaciones/{id}/autorizar.
// Solo lo puede ejecutar un usuario con rol "Auditor" o "Administrador".
// La observación es opcional: el auditor puede dejar un comentario sin ser obligatorio.
using System.ComponentModel.DataAnnotations;

namespace SSI.API.DTOs.Autorizaciones
{
    public class AutorizacionAutorizarDto
    {
        // Observación opcional del auditor al aprobar (ej: "Aprobado con cobertura parcial").
        // Es nullable porque el auditor puede aprobar sin comentar. Máximo 1000 caracteres.
        [StringLength(
            1000,
            ErrorMessage =
                "La observación del auditor no puede superar los 1000 caracteres.")]
        public string? ObservacionAuditor { get; set; }
    }
}
