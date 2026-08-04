using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SSI.API.Models
{
    // ─────────────────────────────────────────────────────────────────────────
    // MODELO: PrestadorPrestacion   (nota: el nombre del archivo tiene un typo
    // histórico — "Pretador" en lugar de "Prestador" — que se mantiene para no
    // romper las migraciones y referencias existentes del proyecto)
    //
    // Tabla intermedia que resuelve la relación MUCHOS A MUCHOS (N:N) entre
    // las entidades Prestador y Prestacion.
    //
    // ¿QUÉ REPRESENTA?
    // Indica qué prestaciones médicas está habilitado para realizar cada
    // prestador. Un médico puede ejecutar muchas prestaciones (p. ej., consulta
    // clínica, electrocardiograma) y una prestación puede ser realizada por
    // muchos prestadores → relación N:N que esta tabla intermedia materializa.
    //
    // ¿CÓMO LA USA EL SISTEMA?
    // Al crear una solicitud de autorización, la API verifica que exista un
    // registro activo (EsActivo = true) en esta tabla para la combinación
    // (IdPrestador, IdPrestacion). Si no existe o está inactivo, la solicitud
    // es rechazada porque el prestador no está habilitado para esa prestación.
    // Esto es una validación de negocio crítica: no cualquier médico puede
    // facturar cualquier práctica médica.
    // ─────────────────────────────────────────────────────────────────────────
    public class PrestadorPrestacion
    {
        // Clave primaria autogenerada. Identifica unívocamente cada vínculo
        // entre un prestador y una prestación.
        [Key]
        public int IdPrestadorPrestacion { get; set; }

        // FK hacia la tabla Prestador. Identifica al médico o profesional
        // que está autorizado a realizar la prestación indicada en IdPrestacion.
        [Display(Name = "Prestador")]
        public int IdPrestador { get; set; }

        // FK hacia la tabla Prestacion. Identifica el servicio o práctica
        // médica que el prestador está habilitado para ejecutar.
        [Display(Name = "Prestación")]
        public int IdPrestacion { get; set; }

        // ── BAJA LÓGICA DE LA RELACIÓN ────────────────────────────────────
        // EsActivo = false deshabilita el vínculo entre el prestador y la
        // prestación sin eliminar el registro. Esto permite revocar el
        // permiso de un prestador para realizar una práctica concreta
        // (p. ej., si venció su certificación) sin afectar el historial
        // de autorizaciones anteriores que ya referenciaron esta relación.
        [Display(Name = "Activo")]
        public bool EsActivo { get; set; } = true;

        // ── PROPIEDADES DE NAVEGACIÓN (Entity Framework Core) ─────────────
        // Permiten usar .Include() en queries LINQ para cargar los objetos
        // relacionados completos en una única consulta SQL (JOIN).

        // Navegación hacia el prestador habilitado.
        [ForeignKey(nameof(IdPrestador))]
        public Prestador Prestador { get; set; }

        // Navegación hacia la prestación habilitada. Permite acceder a
        // propiedades como Nombre, Tope, etc. sin una segunda query.
        [ForeignKey(nameof(IdPrestacion))]
        public Prestacion Prestacion { get; set; }
    }
}
