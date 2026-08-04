// ============================================================
// AutorizacionesTicketController - Generación de ticket PDF
// ============================================================
// Genera un ticket/comprobante en formato PDF para una
// autorización médica aprobada, permitiendo su descarga
// o presentación en el prestador médico.
//
// Tecnología usada: QuestPDF
//   QuestPDF es una librería .NET moderna para generación de PDFs
//   usando un modelo de layout fluent/declarativo (similar a Flutter).
//   Permite definir páginas, secciones, tablas, imágenes y texto
//   con estilos directamente en C#, sin archivos de plantilla externos.
//   Es código abierto y no requiere Ghostscript ni otras dependencias
//   nativas, lo que simplifica el despliegue en Linux/Docker.
//
// Flujo de generación del ticket:
//   1. El controller recibe el ID de la autorización en la URL.
//   2. Extrae IdUsuario y Rol del JWT para verificar que el usuario
//      tenga acceso a esa autorización específica.
//   3. El servicio busca la autorización, valida el acceso y
//      construye el documento PDF con QuestPDF.
//   4. Se devuelve el PDF como archivo binario con Content-Type
//      "application/pdf" y el header Content-Disposition: attachment.
//
// Descarga como archivo PDF (FileContentResult):
//   Mismo mecanismo que la exportación a Excel pero con MIME type PDF.
//   File(bytes, "application/pdf", fileName) hace que el cliente
//   descargue o visualice el PDF según su configuración.
//
// Nota sobre la ruta:
//   Al igual que AutorizacionesExportController, la ruta completa
//   está definida en el [HttpGet(...)] para que sea coherente con
//   la URL de autorizaciones: "api/Autorizaciones/{id}/ticket".
// ============================================================

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SSI.API.Interfaces;

namespace SSI.API.Controllers
{
    // Acceden los mismos roles que pueden ver autorizaciones.
    // Un usuario solo puede descargar el ticket de las autorizaciones
    // que tiene permiso de ver (controlado en el servicio).
    [ApiController]
    [Authorize(
        Roles =
            "Afiliado,Prestador,Empleado,Auditor")]
    public class AutorizacionesTicketController
        : ControllerBase
    {
        // Servicio especializado en la generación de tickets PDF.
        // Encapsula toda la interacción con QuestPDF.
        private readonly IAutorizacionTicketService
            _service;

        // Inyección de dependencia del servicio de tickets.
        public AutorizacionesTicketController(
            IAutorizacionTicketService service)
        {
            _service = service;
        }

        // --------------------------------------------------------
        // GET api/Autorizaciones/{id}/ticket
        // --------------------------------------------------------
        // Genera y descarga el ticket PDF de una autorización.
        // El id en la URL identifica la autorización cuyo comprobante
        // se quiere descargar. Solo funciona si la autorización existe
        // y el usuario tiene permiso para verla.
        // Típicamente se usa solo para autorizaciones en estado
        // "Autorizada", aunque el servicio define esa restricción.
        [HttpGet(
            "api/Autorizaciones/{id:int}/ticket")]
        public async Task<IActionResult>
            GenerarTicket(
                int id)
        {
            // Extraemos IdUsuario y Rol del JWT para que el servicio
            // pueda verificar el acceso a la autorización solicitada.
            var idUsuario =
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier);

            // FindFirstValue devuelve el primer claim de tipo Role.
            // Suficiente porque cada usuario tiene un solo rol activo.
            var rol =
                User.FindFirstValue(
                    ClaimTypes.Role);

            // Si el token no contiene los claims necesarios → 401.
            if (string.IsNullOrWhiteSpace(idUsuario) ||
                string.IsNullOrWhiteSpace(rol))
            {
                return Unauthorized(
                    new
                    {
                        mensaje =
                            "No se pudo identificar " +
                            "al usuario autenticado."
                    });
            }

            // El servicio: busca la autorización, verifica acceso,
            // construye el documento PDF con QuestPDF y devuelve los bytes.
            var resultado =
                await _service
                    .GenerarTicketPdfAsync(
                        id,
                        idUsuario,
                        rol);

            // Si hay error (sin permiso, estado inválido, etc.) → 403 Forbidden.
            // Se usa 403 en lugar de 404 para no revelar si el recurso existe
            // a usuarios sin permiso. El mensaje del servicio es descriptivo.
            if (!string.IsNullOrWhiteSpace(
                    resultado.Error))
            {
                return StatusCode(
                    StatusCodes.Status403Forbidden,
                    new
                    {
                        mensaje =
                            resultado.Error
                    });
            }

            // Si el PDF no pudo generarse (bytes nulos o vacíos) → 404.
            // Caso infrecuente; podría ocurrir si QuestPDF falla internamente.
            if (resultado.Archivo is null ||
                resultado.Archivo.Length == 0)
            {
                return NotFound(
                    new
                    {
                        mensaje =
                            "No se pudo generar el ticket."
                    });
            }

            // File() con MIME type "application/pdf":
            //   - Body: los bytes del PDF generado por QuestPDF.
            //   - Content-Type: application/pdf (el estándar para PDFs).
            //   - Content-Disposition: attachment con el nombre del archivo,
            //     forzando la descarga en lugar de visualización inline.
            // El nombre del archivo (resultado.NombreArchivo) suele tener
            // formato "Ticket_Autorizacion_{id}.pdf".
            return File(
                resultado.Archivo,
                "application/pdf",
                resultado.NombreArchivo);
        }
    }
}
