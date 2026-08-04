// CONTRATO del servicio de exportación de autorizaciones a Excel.
// Responsabilidad única: generar el archivo Excel con el listado de autorizaciones.
// Separar esta responsabilidad en su propia interfaz respeta el principio de Responsabilidad Única (SRP).
// Implementado por: AutorizacionExportService (carpeta Services/).
// Registrado en Program.cs con: AddScoped<IAutorizacionExportService, AutorizacionExportService>()
namespace SSI.API.Interfaces
{
    public interface IAutorizacionExportService
    {
        // Genera un archivo Excel con las autorizaciones filtradas.
        // idUsuario y rol permiten filtrar solo las autorizaciones que el usuario tiene permitido ver
        // (ej: un Prestador solo ve sus propias autorizaciones, un Auditor ve todas).
        // Devuelve tupla: bytes del archivo Excel, nombre sugerido del archivo, o mensaje de error.
        Task<(
            byte[]? Archivo,
            string? NombreArchivo,
            string? Error)>
            ExportarExcelAsync(
                string? buscar,
                string? estado,
                string idUsuario,
                string rol);
    }
}
