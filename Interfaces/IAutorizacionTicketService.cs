// CONTRATO del servicio de generación de tickets PDF de autorización.
// Genera el comprobante en PDF que el afiliado/prestador presenta al recibir la prestación.
// Al igual que IAutorizacionExportService, es una responsabilidad separada que sigue el principio SRP.
// Implementado por: AutorizacionTicketService (carpeta Services/).
// Registrado en Program.cs con: AddScoped<IAutorizacionTicketService, AutorizacionTicketService>()
namespace SSI.API.Interfaces
{
    public interface IAutorizacionTicketService
    {
        // Genera el PDF del ticket para una autorización.
        // Valida que el usuario tenga permiso para acceder a esa autorización (control por rol).
        // Devuelve los bytes del PDF, el nombre sugerido del archivo, o un error si no tiene acceso.
        Task<(
            byte[]? Archivo,
            string? NombreArchivo,
            string? Error)>
            GenerarTicketPdfAsync(
                int idAutorizacion,
                string idUsuario,
                string rol);
    }
}
