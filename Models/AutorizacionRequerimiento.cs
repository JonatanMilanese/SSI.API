using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SSI.API.Models
{
    // ─────────────────────────────────────────────────────────────────────────
    // MODELO: AutorizacionRequerimiento
    //
    // Representa un pedido de AMPLIACIÓN DE HISTORIA CLÍNICA dentro del flujo
    // de auditoría médica del sistema SSI.
    //
    // ── FLUJO COMPLETO DE AMPLIACIÓN ─────────────────────────────────────────
    //
    //  1. Una autorización llega al sistema y queda en estado "En revisión"
    //     (un auditor la está evaluando).
    //
    //  2. El Auditor considera que necesita más información clínica del
    //     paciente antes de aprobar o rechazar. Crea un registro en esta
    //     tabla con el detalle de lo que necesita (DetalleRequerimiento).
    //
    //  3. Como consecuencia, la Autorización padre cambia su estado a
    //     "Pendiente de ampliación", quedando a la espera de la respuesta
    //     del Prestador (médico).
    //
    //  4. El Prestador (médico tratante) recibe la notificación, accede al
    //     sistema y completa la respuesta clínica (RespuestaClinica) junto
    //     con el diagnóstico CIE-10 del paciente (IdCie10). El requerimiento
    //     pasa a estado "Respondido".
    //
    //  5. La Autorización vuelve al estado "En revisión" para que el Auditor
    //     retome el análisis con la información recibida.
    //
    // ─────────────────────────────────────────────────────────────────────────
    public class AutorizacionRequerimiento
    {
        // Clave primaria autogenerada por la base de datos.
        [Key]
        public int IdAutorizacionRequerimiento { get; set; }

        // FK hacia la tabla Autorizacion. Vincula este requerimiento con la
        // solicitud de autorización médica que está siendo auditada.
        // Una autorización puede generar más de un requerimiento de ampliación
        // si el auditor necesita información adicional en distintos momentos.
        [Required]
        public int IdAutorizacion { get; set; }

        // Texto ingresado por el Auditor indicando
        // qué información necesita ampliar.
        // Es el "qué necesito saber": puede incluir pedido de estudios previos,
        // justificación médica, epicrisis, indicación del médico derivante, etc.
        [Required]
        [StringLength(1000)]
        public string DetalleRequerimiento { get; set; } =
            string.Empty;

        // Fecha y hora en que el Auditor creó el requerimiento de ampliación.
        // Se inicializa automáticamente con DateTime.Now al instanciar el objeto,
        // garantizando que siempre quede registrado el momento exacto del pedido.
        [Required]
        public DateTime FechaRequerimiento { get; set; } =
            DateTime.Now;

        // Auditor que realizó el pedido.
        // Almacena el Id del usuario (ApplicationUser.Id, que en ASP.NET
        // Identity es un string GUID) del auditor que generó la solicitud
        // de ampliación. Permite auditar quién pidió qué y cuándo.
        [Required]
        [StringLength(450)]
        public string IdUsuarioRequirente { get; set; } =
            string.Empty;

        // Respuesta clínica del Prestador.
        // Texto libre donde el médico explica la situación clínica del paciente,
        // justifica la prestación solicitada y aporta la información que el
        // auditor necesitaba. Es nullable porque solo se completa cuando el
        // Prestador responde (Estado = "Respondido").
        [StringLength(2000)]
        public string? RespuestaClinica { get; set; }

        // El Prestador puede completar o actualizar
        // el diagnóstico al responder.
        // FK nullable hacia la tabla Cie10. El Prestador selecciona el código
        // de diagnóstico CIE-10 del paciente al responder, lo que aporta
        // contexto clínico estandarizado al auditor para fundamentar su decisión.
        // Es nullable porque solo existe cuando el Prestador ha respondido.
        public int? IdCie10 { get; set; }

        // Fecha y hora en que el Prestador completó y envió su respuesta.
        // Es nullable porque no existe hasta que el Prestador responde.
        // Permite calcular tiempos de respuesta y detectar requerimientos
        // pendientes hace mucho tiempo.
        public DateTime? FechaRespuesta { get; set; }

        // Prestador que respondió.
        // Id del usuario (ApplicationUser.Id) del Prestador que completó la
        // respuesta clínica. Es nullable porque solo se conoce al momento de
        // la respuesta. Permite trazar quién respondió, útil para auditorías.
        [StringLength(450)]
        public string? IdUsuarioRespondedor { get; set; }

        // ── ESTADO DEL REQUERIMIENTO ──────────────────────────────────────
        // Controla el ciclo de vida del requerimiento. Solo puede tomar
        // dos valores:
        //   · "Pendiente"   → el Auditor ya pidió la ampliación, pero el
        //                     Prestador aún no respondió.
        //   · "Respondido"  → el Prestador completó RespuestaClinica e IdCie10,
        //                     y la Autorización padre volvió a "En revisión".
        // El valor por defecto es "Pendiente" porque el requerimiento se crea
        // antes de que exista respuesta alguna.
        [Required]
        [StringLength(50)]
        public string Estado { get; set; } =
            "Pendiente";

        // ── PROPIEDADES DE NAVEGACIÓN (Entity Framework Core) ─────────────
        // Navegaciones
        // Estas propiedades permiten hacer .Include() en queries LINQ para
        // obtener los objetos completos relacionados en una sola consulta SQL.

        // Navegación hacia la Autorización padre de este requerimiento.
        // Permite acceder a todos los datos de la solicitud (afiliado,
        // prestación, prestador, etc.) sin una query adicional.
        [ForeignKey(nameof(IdAutorizacion))]
        public Autorizacion Autorizacion { get; set; } =
            null!;

        // Navegación hacia el diagnóstico CIE-10 informado por el Prestador.
        // Es nullable porque solo existe si el Prestador ya respondió.
        [ForeignKey(nameof(IdCie10))]
        public Cie10? Cie10 { get; set; }

        // Navegación hacia el usuario Auditor que generó el requerimiento.
        // Permite mostrar el nombre del auditor en la interfaz sin una
        // consulta adicional cuando se usa .Include(x => x.UsuarioRequirente).
        [ForeignKey(nameof(IdUsuarioRequirente))]
        public ApplicationUser UsuarioRequirente
        {
            get;
            set;
        } = null!;

        // Navegación hacia el usuario Prestador que respondió el requerimiento.
        // Es nullable porque puede no existir aún (cuando Estado = "Pendiente").
        [ForeignKey(nameof(IdUsuarioRespondedor))]
        public ApplicationUser? UsuarioRespondedor
        {
            get;
            set;
        }
    }
}
