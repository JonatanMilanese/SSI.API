// DTO de RESUMEN de Autorización para grillas/listados.
// Se usa en la respuesta paginada de GET /api/autorizaciones.
// Contiene solo los campos necesarios para mostrar la grilla (no todos los datos del detalle).
// Al hacer clic en una fila, el frontend usa IdAutorizacion para llamar a GET /api/autorizaciones/{id}
// y obtener el AutorizacionDto completo con todos los campos.
namespace SSI.API.DTOs.Autorizaciones
{
    public class AutorizacionResumenDto
    {
        // Clave primaria para navegar al detalle.
        public int IdAutorizacion { get; set; }

        // Número de solicitud agrupador (puede haber varias autorizaciones con el mismo número de solicitud).
        public string NumeroSolicitud { get; set; } =
            string.Empty;

        // Número único de esta autorización individual.
        public string NumeroAutorizacion { get; set; } =
            string.Empty;

        // Id del afiliado (para filtros y navegación).
        public int IdAfiliado { get; set; }

        // Número de afiliado para mostrar en la grilla (desnormalizado).
        public string NumeroAfiliado { get; set; } =
            string.Empty;

        // Nombre completo del afiliado para mostrar en la grilla (desnormalizado).
        public string NombreAfiliado { get; set; } =
            string.Empty;

        // Id del prestador (para filtros).
        public int IdPrestador { get; set; }

        // Nombre del prestador para mostrar en la grilla (desnormalizado).
        public string NombrePrestador { get; set; } =
            string.Empty;

        // Id de la prestación autorizada.
        public int IdPrestacion { get; set; }

        // Código de la prestación para mostrar en la grilla (desnormalizado).
        public string CodigoPrestacion { get; set; } =
            string.Empty;

        // Descripción de la prestación para mostrar en la grilla (desnormalizado).
        public string DescripcionPrestacion { get; set; } =
            string.Empty;

        // Cantidad de sesiones/unidades autorizadas.
        public int Cantidad { get; set; }

        // Fecha en que el prestador creó la solicitud.
        public DateTime FechaSolicitud { get; set; }

        // Estado actual: "Pendiente", "Autorizada", "Rechazada", "Requerida", "Anulada".
        public string Estado { get; set; } =
            string.Empty;

        // Indica si la solicitud fue marcada como urgente. Las urgentes se priorizan en la grilla.
        public bool EsUrgente { get; set; }
    }
}
