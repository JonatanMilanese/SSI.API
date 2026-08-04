// ============================================================
//  Autorizacion.cs
//  Entidad principal del sistema SSI.
//  Representa una solicitud de autorización de prestación médica
//  y su ciclo de vida completo: desde que la crea el prestador
//  hasta que el auditor la resuelve.
//
//  Estructura del modelo:
//  - Identificación única (número legible + ID numérico)
//  - Vínculos con Afiliado, Plan, Prestador, Institución, Prestación y CIE10
//  - Valores económicos: presupuesto, coseguros
//  - Fechas de solicitud, respuesta y vencimientos
//  - Estado actual del flujo
//  - Trazabilidad: qué usuario creó y quién hizo la última acción
// ============================================================

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SSI.API.Models
{
    public class Autorizacion
    {
        // Clave primaria autonumérica (la genera SQL Server)
        [Key]
        public int IdAutorizacion { get; set; }

        // Número que agrupa todas las autorizaciones creadas
        // dentro de una misma carga del usuario.
        // Ejemplo: SOL-2026-000001
        [Required]
        [StringLength(30)]
        [Display(Name = "Número de solicitud")]
        public string NumeroSolicitud { get; set; } =
            string.Empty;

        // Número legible para mostrar al usuario: formato AUT-AAAA-NNNNNN
        // Lo genera el sistema en el POST de Create, nunca lo ingresa el usuario
        // Identificador individual de la autorización.
        [Required]
        [StringLength(30)]
        [Display(Name = "Número de autorización")]
        public string NumeroAutorizacion { get; set; } =
            string.Empty;

        // == Afiliado y Plan ===========================================

        // Afiliado que requiere la prestación (obligatorio)
        [Required]
        [Display(Name = "Afiliado")]
        public int IdAfiliado { get; set; }

        // Plan con el que se solicita la autorización (nullable porque
        // en ciertos casos puede no estar definido al inicio)
        [Display(Name = "Plan solicitado")]
        public int? IdPlanSolicitado { get; set; }

        // Plan que el auditor asigna definitivamente al autorizar
        // (puede diferir del solicitado si el auditor lo cambia)
        [Display(Name = "Plan final")]
        public int? IdPlanFinal { get; set; }

        // == Diagnóstico y textos clínicos =============================

        // Código CIE10 del diagnóstico (opcional, pero recomendable)
        [Display(Name = "Diagnóstico (CIE10)")]
        public int? IdCie10 { get; set; }

        // Descripción clínica que escribe el prestador al solicitar
        [StringLength(1000)]
        [Display(Name = "Detalle de la solicitud")]
        public string? DetalleSolicitud { get; set; }

        // Nota que deja el auditor al revisar (solo la ve el equipo interno)
        [StringLength(1000)]
        [Display(Name = "Observaciones del auditor")]
        public string? ObservacionAuditor { get; set; }

        // Observaciones generales (puede usarlo el prestador o el empleado)
        [StringLength(500)]
        [Display(Name = "Motivo / Observaciones")]
        public string? Observaciones { get; set; }

        // == Prestador, Institución y Prestación =======================

        // Médico o profesional que realiza la prestación (obligatorio)
        [Required]
        [Display(Name = "Prestador")]
        public int IdPrestador { get; set; }

        // Clínica u hospital donde se realiza (opcional si es ambulatoria)
        [Display(Name = "Institución")]
        public int? IdInstitucion { get; set; }

        // Prestación médica solicitada (obligatoria)
        [Required]
        [Display(Name = "Prestación")]
        public int IdPrestacion { get; set; }

        // Cantidad solicitada de la prestación.
        // Ejemplo: 1 consulta, 10 sesiones de kinesiología, etc.
        [Required]
        [Range(
            1,
            int.MaxValue,
            ErrorMessage =
                "La cantidad debe ser mayor que cero.")]
        [Display(Name = "Cantidad")]
        public int Cantidad { get; set; } = 1;

        // == Valores y coseguros =======================================

        // Indica si la prestación requiere presupuesto previo.
        // Este flag NO lo define el usuario: lo determina el nomenclador
        // (la entidad Prestacion) y el controlador lo sobreescribe.
        [Display(Name = "Es por presupuesto")]
        public bool EsPorPresupuesto { get; set; }

        // Importe que cotizó el prestador (solo si EsPorPresupuesto = true)
        // Todos los importes se almacenan como pesos enteros.
        [Column(TypeName = "decimal(18,0)")]
        [Display(Name = "Importe presupuesto")]
        public decimal? ImportePresupuesto { get; set; }

        // Valor final de la prestación (calculado en el controlador)
        // Si no es por presupuesto = ImporteBase de la prestación
        // Si es por presupuesto = ImportePresupuesto ingresado
        [Column(TypeName = "decimal(18,0)")]
        [Display(Name = "Valor prestación")]
        public decimal? ValorPrestacion { get; set; }

        // Parte del valor que paga el afiliado (según % del Plan)
        [Column(TypeName = "decimal(18,0)")]
        [Display(Name = "Coseguro afiliado")]
        public decimal? CoseguroAfiliado { get; set; }

        // Parte del valor que cubre la obra social (Valor - CoseguroAfiliado)
        [Column(TypeName = "decimal(18,0)")]
        [Display(Name = "Coseguro obra social")]
        public decimal? CoseguroObraSocial { get; set; }

        // == Fechas y estado ===========================================

        // Fecha en que se creó la solicitud (por defecto: hoy)
        [Required]
        [Display(Name = "Fecha de solicitud")]
        [DataType(DataType.Date)]
        public DateTime FechaSolicitud { get; set; } =
            DateTime.Now;

        // Fecha en que fue autorizada (se setea automáticamente al autorizar)
        [Display(Name = "Fecha de autorización")]
        [DataType(DataType.Date)]
        public DateTime? FechaAutorizacion { get; set; }

        // Fecha de la última respuesta del auditor (Autorizada o Rechazada)
        [Display(Name = "Fecha de respuesta")]
        [DataType(DataType.Date)]
        public DateTime? FechaRespuesta { get; set; }

        // Fecha límite para que el auditor responda (solicitud + 30 días)
        [Display(Name = "Vencimiento solicitud")]
        [DataType(DataType.Date)]
        public DateTime? FechaVencimientoSolicitud { get; set; }

        // Fecha hasta la que es válida la autorización (autorización + 30 días)
        [Display(Name = "Vencimiento autorización")]
        [DataType(DataType.Date)]
        public DateTime? FechaVencimientoAutorizacion { get; set; }

        // Estado actual de la autorización.
        // Valores posibles: En revisión, Ampliación de Historia Clínica,
        //                   Autorizada, Rechazada, Anulada, Vencida
        [Required]
        [StringLength(50)]
        [Display(Name = "Estado")]
        public string Estado { get; set; } =
            "En revisión";

        // Marca si la solicitud es urgente (afecta la prioridad en el listado)
        [Display(Name = "Urgente")]
        public bool EsUrgente { get; set; }

        // == Trazabilidad (auditoría) ==================================

        // ID del usuario de Identity que creó la solicitud
        // StringLength(450) porque Identity usa GUIDs como IDs de usuario
        [StringLength(450)]
        [Display(Name = "Usuario solicitante")]
        public string? IdUsuarioSolicitante { get; set; }

        // ID del último usuario que modificó la autorización
        [StringLength(450)]
        [Display(Name = "Usuario última acción")]
        public string? IdUsuarioUltimaAccion { get; set; }

        // == Propiedades de navegación =================================
        // EF Core usa estas propiedades para hacer los Include() y cargar
        // los objetos relacionados cuando se consulta una autorización.

        [ForeignKey(nameof(IdAfiliado))]
        public Afiliado Afiliado { get; set; } =
            null!;

        [ForeignKey(nameof(IdPlanSolicitado))]
        public Plan? PlanSolicitado { get; set; }

        // Plan que asignó el auditor al resolver (puede ser null si aún no se resolvió)
        [ForeignKey(nameof(IdPlanFinal))]
        public Plan? PlanFinal { get; set; }

        [ForeignKey(nameof(IdPrestador))]
        public Prestador Prestador { get; set; } =
           null!;

        [ForeignKey(nameof(IdInstitucion))]
        public Institucion? Institucion { get; set; }

        [ForeignKey(nameof(IdPrestacion))]
        public Prestacion Prestacion { get; set; } =
            null!;

        [ForeignKey(nameof(IdCie10))]
        public Cie10? Cie10 { get; set; }

        // Navegaciones a los usuarios de Identity (para mostrar quién creó/modificó)
        [ForeignKey(nameof(IdUsuarioSolicitante))]
        public ApplicationUser?
            UsuarioSolicitante
        { get; set; }

        [ForeignKey(nameof(IdUsuarioUltimaAccion))]
        public ApplicationUser?
            UsuarioUltimaAccion
        { get; set; }
    }
}
