using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SSI.API.Models
{
    // ─────────────────────────────────────────────────────────────────────────
    // MODELO: AfiliadoPrestacionUso  ←  EL CORAZÓN DE LA REGLA DEL TOPE ANUAL
    //
    // Esta tabla registra cuántas veces un afiliado utilizó (o fue autorizado
    // para utilizar) una prestación determinada durante un mes y año concretos.
    //
    // ¿POR QUÉ EXISTE?
    // Muchas prestaciones médicas tienen un límite máximo de autorizaciones
    // por período (llamado "tope"). Por ejemplo: "se autoriza un máximo de
    // 2 consultas de kinesiología por mes". Este modelo permite al sistema
    // consultar cuántas autorizaciones ya se emitieron para el par
    // (afiliado, prestación) en el período vigente y compararlo con el tope
    // definido en la tabla Prestacion.TopeAnual / TopeMensual.
    //
    // FLUJO DE USO:
    //   1. El afiliado solicita una autorización para una prestación.
    //   2. La API busca (o crea) el registro correspondiente en esta tabla
    //      para el afiliado, la prestación, el año y el mes actuales.
    //   3. Compara CantidadAutorizada con el tope configurado.
    //   4. Si CantidadAutorizada < tope  →  autoriza automáticamente y
    //      suma 1 a CantidadAutorizada.
    //   5. Si CantidadAutorizada >= tope →  la autorización queda pendiente
    //      de revisión por un auditor.
    //
    // ÍNDICE ÚNICO:
    // En la configuración del DbContext (o en una migración) se define un
    // índice único sobre (IdAfiliado, IdPrestacion, Anio, Mes) para
    // garantizar que nunca existan dos filas duplicadas para el mismo
    // período. Sin este índice, condiciones de carrera podrían generar
    // contadores incorrectos.
    // ─────────────────────────────────────────────────────────────────────────
    public class AfiliadoPrestacionUso
    {
        // Clave primaria autogenerada por la base de datos (IDENTITY).
        [Key]
        public int IdAfiliadoPrestacionUso { get; set; }

        // FK hacia la tabla Afiliado. Identifica al beneficiario cuyo consumo
        // se está contabilizando. Es Required porque sin afiliado el registro
        // no tiene sentido.
        [Required]
        public int IdAfiliado { get; set; }

        // FK hacia la tabla Prestacion. Identifica el servicio médico cuyo
        // uso se contabiliza (p. ej., consulta médica, análisis de sangre,
        // sesión de kinesiología). Es Required por la misma razón anterior.
        [Required]
        public int IdPrestacion { get; set; }

        // Año calendario al que pertenece el contador (p. ej., 2024, 2025).
        // Junto con Mes forma el "período" de control. Al iniciar un nuevo
        // año el sistema no borra los registros; simplemente crea nuevas
        // filas con el año actualizado, preservando el historial.
        [Required]
        public int Anio { get; set; }

        // Mes dentro del año (1 = enero, 12 = diciembre).
        // El atributo [Range(1, 12)] valida automáticamente que el valor
        // esté dentro del rango válido antes de persistir en la base de datos.
        [Required]
        [Range(1, 12)]
        public int Mes { get; set; }

        // Cantidad de veces que el afiliado ya fue autorizado para esta
        // prestación en el período (Anio, Mes). Es el contador central que
        // la API incrementa en cada autorización aprobada y compara contra
        // el tope para decidir si autorizar automáticamente o escalar al auditor.
        // [Range(0, int.MaxValue)] garantiza que nunca sea negativo.
        [Required]
        [Range(0, int.MaxValue)]
        public int CantidadAutorizada { get; set; }

        // ── PROPIEDADES DE NAVEGACIÓN (Entity Framework Core) ─────────────
        // Estas propiedades permiten usar .Include(x => x.Afiliado) en las
        // consultas LINQ para cargar el objeto completo relacionado en una
        // sola query SQL (JOIN). EF Core las resuelve gracias al atributo
        // [ForeignKey] que indica qué columna es la FK.

        // Navegación hacia el afiliado dueño de este contador de uso.
        [ForeignKey(nameof(IdAfiliado))]
        public Afiliado Afiliado { get; set; } = null!;

        // Navegación hacia la prestación que se está contabilizando.
        // Permite acceder a sus propiedades (Nombre, Tope, etc.) sin
        // necesidad de una segunda consulta a la base de datos.
        [ForeignKey(nameof(IdPrestacion))]
        public Prestacion Prestacion { get; set; } = null!;
    }
}
