// ============================================================
// AutorizacionesExportController - Exportación a Excel
// ============================================================
// Permite descargar el listado de autorizaciones como un
// archivo Excel (.xlsx) generado dinámicamente en el servidor.
//
// Tecnología usada: ClosedXML
//   ClosedXML es una librería .NET que envuelve Open XML SDK
//   y permite crear/manipular archivos Excel de manera sencilla
//   mediante una API orientada a objetos (workbooks, worksheets,
//   celdas, estilos, etc.) sin depender de Excel instalado.
//
// Flujo de la exportación:
//   1. El controller recibe los filtros de búsqueda (mismos que el GET).
//   2. Extrae el IdUsuario y Rol del JWT para aplicar los mismos
//      filtros de acceso que en ObtenerPaginado (cada rol solo
//      exporta lo que puede ver en pantalla).
//   3. El servicio construye el workbook con ClosedXML y devuelve
//      los bytes del archivo (.xlsx) junto con el nombre sugerido.
//   4. El controller usa File() para devolver el binario como
//      FileContentResult con el Content-Type correcto.
//
// Descarga como archivo binario (FileContentResult):
//   File(bytes, contentType, fileName) es un helper de ControllerBase
//   que establece en la respuesta:
//     Content-Type: application/vnd.openxmlformats-...spreadsheetml.sheet
//     Content-Disposition: attachment; filename="nombre.xlsx"
//   El navegador o el cliente HTTP lo interpreta como descarga de archivo.
//
// Nota sobre la ruta:
//   Este controller define la ruta completa en [HttpGet(...)], no usa
//   [Route("api/[controller]")] en la clase. Esto permite que la URL
//   sea "api/Autorizaciones/exportar/excel" (coherente con el resto
//   de los endpoints de autorizaciones) aunque esté en otro controller.
// ============================================================

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SSI.API.Interfaces;

namespace SSI.API.Controllers
{
    // [ApiController] para convenciones automáticas de ASP.NET Core.
    // [Authorize] con los mismos roles que el controller principal:
    // solo pueden exportar quienes también pueden ver autorizaciones.
    [ApiController]
    [Authorize(
        Roles =
            "Afiliado,Prestador,Empleado,Auditor")]
    public class AutorizacionesExportController
        : ControllerBase
    {
        // Servicio especializado en exportación.
        // Encapsula toda la lógica de generación del Excel con ClosedXML.
        private readonly IAutorizacionExportService
            _service;

        // Inyección de dependencia del servicio de exportación.
        public AutorizacionesExportController(
            IAutorizacionExportService service)
        {
            _service = service;
        }

        // --------------------------------------------------------
        // GET api/Autorizaciones/exportar/excel?buscar=...&estado=...
        // --------------------------------------------------------
        // Genera y descarga el Excel con el listado de autorizaciones.
        // Acepta los mismos filtros que el endpoint de paginado
        // para que el usuario exporte exactamente lo que está viendo.
        // No tiene paginación: exporta TODOS los registros que
        // cumplan los filtros (limitado por los permisos del rol).
        [HttpGet(
            "api/Autorizaciones/exportar/excel")]
        public async Task<IActionResult>
            ExportarExcel(
                [FromQuery] string? buscar = null,
                [FromQuery] string? estado = null)
        {
            // Extraemos IdUsuario y Rol del JWT para que el servicio
            // aplique el mismo filtrado de acceso que en la API de listado.
            // Un Afiliado solo exporta sus propias autorizaciones, etc.
            var idUsuario =
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier);

            // FindFirstValue devuelve el PRIMER rol del usuario en el token.
            // Esto funciona correctamente porque los usuarios del sistema
            // tienen un único rol activo.
            var rol =
                User.FindFirstValue(
                    ClaimTypes.Role);

            // Si el token no tiene los claims esperados → 401 Unauthorized.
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

            // El servicio construye el workbook con ClosedXML,
            // genera los bytes del .xlsx y devuelve también el nombre del archivo.
            var resultado =
                await _service.ExportarExcelAsync(
                    buscar,
                    estado,
                    idUsuario,
                    rol);

            // Si hubo error de negocio (ej.: filtro inválido) → 409 Conflict.
            if (!string.IsNullOrWhiteSpace(
                    resultado.Error))
            {
                return Conflict(
                    new
                    {
                        mensaje =
                            resultado.Error
                    });
            }

            // Si el servicio no pudo generar el archivo (byte array nulo o vacío)
            // → 404 Not Found. Esto podría ocurrir si no hay datos para exportar.
            if (resultado.Archivo is null ||
                resultado.Archivo.Length == 0)
            {
                return NotFound(
                    new
                    {
                        mensaje =
                            "No se pudo generar el archivo."
                    });
            }

            // File() crea un FileContentResult que:
            //   - Envía el array de bytes como body de la respuesta HTTP.
            //   - Establece Content-Type con el MIME type de Excel (.xlsx).
            //   - Agrega Content-Disposition: attachment con el nombre del archivo,
            //     lo que hace que el navegador lo descargue en lugar de mostrarlo.
            return File(
                resultado.Archivo,
                "application/vnd.openxmlformats-" +
                "officedocument.spreadsheetml.sheet",
                resultado.NombreArchivo);
        }
    }
}
