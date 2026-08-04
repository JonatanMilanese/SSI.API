// DTO de RESPUESTA de un Requerimiento de Autorización.
// Representa el estado completo del requerimiento incluyendo el pedido del auditor
// y la respuesta del prestador (si ya respondió).
// Se devuelve en GET /api/autorizacion-requerimientos/{id} y en listados por autorización.
namespace SSI.API.DTOs.AutorizacionRequerimientos
{
    public class AutorizacionRequerimientoDto
    {
        // Clave primaria del requerimiento en la BD.
        public int IdAutorizacionRequerimiento
        {
            get;
            set;
        }

        // Id de la autorización a la que pertenece este requerimiento.
        public int IdAutorizacion { get; set; }

        // Número legible de la autorización (ej: "AUT-2024-00123"). Desnormalizado para mostrar en UI.
        public string NumeroAutorizacion { get; set; } =
            string.Empty;

        // Texto del requerimiento enviado por el auditor al prestador.
        public string DetalleRequerimiento { get; set; } =
            string.Empty;

        // Fecha y hora en que el auditor creó el requerimiento.
        public DateTime FechaRequerimiento { get; set; }

        // Id (GUID) del auditor que generó el requerimiento.
        public string IdUsuarioRequirente { get; set; } =
            string.Empty;

        // Nombre completo del auditor que generó el requerimiento (desnormalizado para mostrar en UI).
        public string NombreUsuarioRequirente { get; set; } =
            string.Empty;

        // Respuesta clínica del prestador. Null si aún no fue respondido.
        public string? RespuestaClinica { get; set; }

        // Id del diagnóstico CIE-10 que el prestador incluye en su respuesta. Null si no respondió.
        public int? IdCie10 { get; set; }

        // Código del CIE-10 seleccionado por el prestador (ej: "J06.9"). Desnormalizado.
        public string? CodigoCie10 { get; set; }

        // Descripción del CIE-10 seleccionado (ej: "Infección aguda de vías respiratorias"). Desnormalizado.
        public string? DescripcionCie10 { get; set; }

        // Fecha y hora en que el prestador respondió el requerimiento. Null si no respondió aún.
        public DateTime? FechaRespuesta { get; set; }

        // Id (GUID) del prestador que respondió el requerimiento. Null si no respondió.
        public string? IdUsuarioRespondedor { get; set; }

        // Nombre completo del prestador que respondió. Desnormalizado. Null si no respondió.
        public string? NombreUsuarioRespondedor { get; set; }

        // Estado del requerimiento: "Pendiente" (sin respuesta) o "Respondido" (prestador respondió).
        public string Estado { get; set; } =
            string.Empty;
    }
}
