// DTO de RESPUESTA al crear una solicitud de autorización.
// El sistema devuelve este DTO después de procesar el POST /api/autorizaciones.
// Agrupa todas las autorizaciones generadas (una por prestación solicitada)
// bajo un número de solicitud común, para que el prestador pueda rastrear la solicitud completa.
namespace SSI.API.DTOs.Autorizaciones
{
    public class AutorizacionSolicitudResultadoDto
    {
        // Número agrupador de la solicitud (ej: "SOL-2024-00001").
        // Todas las autorizaciones generadas comparten este número de solicitud.
        public string NumeroSolicitud { get; set; } =
            string.Empty;

        // Cantidad total de autorizaciones generadas (igual a la cantidad de prestaciones solicitadas).
        public int CantidadAutorizaciones { get; set; }

        // Lista con el detalle completo de cada autorización generada.
        // Cada elemento es un AutorizacionDto con su propio número y estado inicial.
        public List<AutorizacionDto>
            Autorizaciones
        { get; set; } = new();
    }
}
