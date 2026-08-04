using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SSI.API.Models
{
    // ─────────────────────────────────────────────────────────────────────────
    // MODELO: PrestadorInstitucion
    // Tabla intermedia que resuelve la relación MUCHOS A MUCHOS (N:N) entre
    // las entidades Prestador e Institución.
    //
    // ¿QUÉ REPRESENTA?
    // Indica en qué instituciones (clínicas, sanatorios, laboratorios) trabaja
    // o está habilitado un determinado prestador (médico / profesional).
    // Un prestador puede atender en varias instituciones, y una institución
    // puede tener muchos prestadores → relación N:N.
    //
    // ¿CÓMO LA USA EL SISTEMA?
    // Al crear una solicitud de autorización, la API verifica que exista
    // un registro activo (EsActivo = true) en esta tabla para la combinación
    // (IdPrestador, IdInstitucion) ingresada. Si no existe o está inactivo,
    // la solicitud se rechaza porque el prestador no está habilitado en esa
    // institución.
    // ─────────────────────────────────────────────────────────────────────────
    public class PrestadorInstitucion
    {
        // Clave primaria autogenerada. Permite identificar unívocamente
        // cada vínculo prestador-institución incluso si la combinación
        // de FKs no fuera suficientemente única (p. ej., en casos de
        // reactivación de una relación previamente dada de baja).
        [Key]
        public int IdPrestadorInstitucion { get; set; }

        // FK hacia la tabla Prestador. Identifica al médico o profesional
        // que trabaja en la institución referenciada por IdInstitucion.
        [Display(Name = "Prestador")]
        public int IdPrestador { get; set; }

        // FK hacia la tabla Institucion. Identifica el establecimiento de
        // salud donde el prestador está habilitado para atender.
        [Display(Name = "Institución")]
        public int IdInstitucion { get; set; }

        // ── BAJA LÓGICA DE LA RELACIÓN ────────────────────────────────────
        // EsActivo = false significa que el prestador ya no trabaja (o ya no
        // está habilitado) en esa institución, pero la relación histórica se
        // conserva en la base de datos para no romper el historial de
        // autorizaciones que ya referenciaron esta combinación.
        // El valor por defecto es true (vínculo activo al momento del alta).
        [Display(Name = "Activo")]
        public bool EsActivo { get; set; } = true;

        // ── PROPIEDADES DE NAVEGACIÓN (Entity Framework Core) ─────────────
        // Permiten cargar el objeto completo con .Include() en una query LINQ.

        // Navegación hacia el prestador. El atributo [ForeignKey] le indica
        // a EF Core qué columna int es la FK que apunta a Prestador.
        [ForeignKey(nameof(IdPrestador))]
        public Prestador Prestador { get; set; }

        // Navegación hacia la institución. Permite acceder a sus datos
        // (Nombre, TipoInstitucion, etc.) sin una consulta adicional cuando
        // se hace un Include en la query principal.
        [ForeignKey(nameof(IdInstitucion))]
        public Institucion Institucion { get; set; }
    }
}
