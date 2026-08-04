// DTO de RESPUESTA con DETALLE COMPLETO de una Autorización.
// Es el DTO más completo del sistema: contiene toda la información de la autorización
// necesaria para mostrar el detalle, generar el ticket PDF o auditar la solicitud.
// Se devuelve en GET /api/autorizaciones/{id} y en las respuestas de operaciones (autorizar, rechazar, etc).
// A diferencia de AutorizacionResumenDto (para grillas), este tiene todos los campos.
namespace SSI.API.DTOs.Autorizaciones
{
    public class AutorizacionDto
    {
        // Clave primaria de la autorización en la BD.
        public int IdAutorizacion { get; set; }

        // Número de solicitud agrupador (ej: "SOL-2024-00001"). Puede agrupar varias autorizaciones
        // si la solicitud original tenía múltiples prestaciones.
        public string NumeroSolicitud { get; set; } =
            string.Empty;

        // Número único de esta autorización individual (ej: "AUT-2024-00001").
        public string NumeroAutorizacion { get; set; } =
            string.Empty;

        // Id del afiliado que solicitó la autorización.
        public int IdAfiliado { get; set; }

        // Número de afiliado (desnormalizado para mostrar sin consultar la tabla Afiliados).
        public string NumeroAfiliado { get; set; } =
            string.Empty;

        // Nombre completo del afiliado (desnormalizado).
        public string NombreAfiliado { get; set; } =
            string.Empty;

        // Plan que el sistema determinó automáticamente al crear la solicitud. Puede ser null si aún no se calculó.
        public int? IdPlanSolicitado { get; set; }

        // Código del plan solicitado (desnormalizado).
        public string? CodigoPlanSolicitado { get; set; }

        // Nombre del plan solicitado (desnormalizado).
        public string? NombrePlanSolicitado { get; set; }

        // Plan final que se aplica a la autorización. Puede diferir del solicitado si el auditor lo cambió.
        public int? IdPlanFinal { get; set; }

        // Código del plan final (desnormalizado).
        public string? CodigoPlanFinal { get; set; }

        // Nombre del plan final (desnormalizado).
        public string? NombrePlanFinal { get; set; }

        // Diagnóstico CIE-10 asociado a la autorización (puede agregarse al responder un requerimiento).
        public int? IdCie10 { get; set; }

        // Código del CIE-10 (desnormalizado, ej: "J06.9").
        public string? CodigoCie10 { get; set; }

        // Descripción del CIE-10 (desnormalizado).
        public string? DescripcionCie10 { get; set; }

        // Detalle clínico de la solicitud ingresado por el prestador al crear la solicitud.
        public string? DetalleSolicitud { get; set; }

        // Observación del auditor al aprobar, rechazar o cambiar el plan.
        public string? ObservacionAuditor { get; set; }

        // Observaciones generales del prestador al crear la solicitud.
        public string? Observaciones { get; set; }

        // Id del prestador que realizó la solicitud.
        public int IdPrestador { get; set; }

        // Código del prestador (desnormalizado).
        public string CodigoPrestador { get; set; } =
            string.Empty;

        // Nombre del prestador (desnormalizado).
        public string NombrePrestador { get; set; } =
            string.Empty;

        // Institución donde se realizará la prestación. Opcional (puede ser en consultorio del prestador).
        public int? IdInstitucion { get; set; }

        // Código de la institución (desnormalizado). Null si no hay institución.
        public string? CodigoInstitucion { get; set; }

        // Nombre de la institución (desnormalizado). Null si no hay institución.
        public string? NombreInstitucion { get; set; }

        // Id de la prestación médica autorizada.
        public int IdPrestacion { get; set; }

        // Código de la prestación (desnormalizado, ej: "CONSULT-CARD").
        public string CodigoPrestacion { get; set; } =
            string.Empty;

        // Descripción de la prestación (desnormalizado, ej: "Consulta cardiológica").
        public string DescripcionPrestacion { get; set; } =
            string.Empty;

        // Cantidad de sesiones/unidades autorizadas de la prestación.
        public int Cantidad { get; set; }

        // Indica si la prestación requiere presupuesto previo del prestador.
        public bool EsPorPresupuesto { get; set; }

        // Importe del presupuesto presentado por el prestador. Solo aplica si EsPorPresupuesto=true.
        public decimal? ImportePresupuesto { get; set; }

        // Valor total de la prestación calculado por el sistema.
        public decimal? ValorPrestacion { get; set; }

        // Porción del costo que paga el afiliado (coseguro).
        public decimal? CoseguroAfiliado { get; set; }

        // Porción del costo que cubre la obra social.
        public decimal? CoseguroObraSocial { get; set; }

        // Fecha y hora en que el prestador creó la solicitud.
        public DateTime FechaSolicitud { get; set; }

        // Fecha y hora en que el auditor aprobó la autorización. Null si no fue aprobada aún.
        public DateTime? FechaAutorizacion { get; set; }

        // Fecha y hora de la última respuesta/acción sobre la autorización.
        public DateTime? FechaRespuesta { get; set; }

        // Fecha límite para que el auditor procese la solicitud pendiente.
        public DateTime? FechaVencimientoSolicitud
        {
            get;
            set;
        }

        // Fecha límite para que el afiliado/prestador use la autorización ya aprobada.
        public DateTime? FechaVencimientoAutorizacion
        {
            get;
            set;
        }

        // Fecha que corresponde controlar según
        // la situación actual de la autorización.
        // Si está pendiente → FechaVencimientoSolicitud; si está aprobada → FechaVencimientoAutorizacion.
        public DateTime? FechaVencimientoAplicable
        {
            get;
            set;
        }

        // Se calcula al consultar.
        // No se almacena en la base.
        // true si la fecha de vencimiento aplicable ya pasó.
        public bool EstaVencida { get; set; }

        // Estado actual de la autorización: "Pendiente", "Autorizada", "Rechazada", "Requerida", "Anulada".
        public string Estado { get; set; } =
            string.Empty;

        // Indica si la solicitud fue marcada como urgente por el prestador al crearla.
        public bool EsUrgente { get; set; }

        // Id del usuario (prestador o afiliado) que creó la solicitud.
        public string? IdUsuarioSolicitante { get; set; }

        // Nombre completo del usuario que creó la solicitud (desnormalizado).
        public string? NombreUsuarioSolicitante
        {
            get;
            set;
        }

        // Id del usuario que realizó la última acción sobre la autorización (auditor que aprobó/rechazó).
        public string? IdUsuarioUltimaAccion { get; set; }

        // Nombre del usuario que realizó la última acción (desnormalizado).
        public string? NombreUsuarioUltimaAccion
        {
            get;
            set;
        }
    }
}
