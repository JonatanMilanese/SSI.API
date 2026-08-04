using System.ComponentModel.DataAnnotations;

namespace SSI.API.Models
{
    // ─────────────────────────────────────────────────────────────────────────
    // MODELO: Institucion
    // Representa un establecimiento de salud donde se llevan a cabo las
    // prestaciones médicas: puede ser una Clínica, Sanatorio, Laboratorio,
    // Hospital, Centro de Diagnóstico, etc.
    // La relación entre Prestador e Institución se gestiona a través de la
    // tabla intermedia PrestadorInstitucion (relación N:N), lo que permite
    // que un mismo prestador trabaje en varias instituciones y una institución
    // cuente con múltiples prestadores.
    // ─────────────────────────────────────────────────────────────────────────
    public class Institucion
    {
        // Clave primaria autogenerada por la base de datos.
        [Key]
        public int IdInstitucion { get; set; }

        // Código único de identificación de la institución dentro del padrón
        // de la obra social. Facilita la búsqueda y evita depender sólo del
        // nombre, que puede tener variantes ortográficas.
        [Required]
        [StringLength(20)]
        [Display(Name = "Código")]
        public string Codigo { get; set; } = string.Empty;

        // Nombre oficial o razón social de la institución
        // (p. ej., "Clínica San Martín S.A.", "Laboratorio Bioquímico Central").
        [Required]
        [StringLength(150)]
        [Display(Name = "Nombre / Razón Social")]
        public string Nombre { get; set; } = string.Empty;

        // Categoría o tipo de establecimiento. Ejemplos comunes:
        //   · "Clínica"      → internación y cirugía de mediana complejidad
        //   · "Sanatorio"    → internación de alta complejidad
        //   · "Laboratorio"  → análisis clínicos y diagnóstico
        //   · "Hospital"     → establecimientos públicos de alta complejidad
        // Permite filtrar instituciones por tipo en la interfaz de usuario.
        [StringLength(100)]
        [Display(Name = "Tipo de institución")]
        public string? TipoInstitucion { get; set; }   // Clínica, Sanatorio, Laboratorio, etc.

        // Ciudad o localidad donde se ubica la institución.
        // Es nullable porque puede no informarse al momento del alta.
        [StringLength(150)]
        [Display(Name = "Localidad")]
        public string? Localidad { get; set; }

        // Dirección física de la sede principal de la institución.
        [StringLength(200)]
        [Display(Name = "Domicilio")]
        public string? Domicilio { get; set; }

        // Teléfono de contacto de la institución (central o admisión).
        [StringLength(30)]
        [Display(Name = "Teléfono")]
        public string? Telefono { get; set; }

        // Correo electrónico institucional. El atributo [EmailAddress] de
        // Data Annotations valida automáticamente el formato del campo.
        [StringLength(100)]
        [EmailAddress]
        [Display(Name = "Email")]
        public string? Email { get; set; }

        // ── BAJA LÓGICA ───────────────────────────────────────────────────
        // Alta / baja lógica
        // EsActivo = false indica que la institución fue dada de baja y no
        // puede figurar en nuevas solicitudes de autorización. No se elimina
        // el registro para preservar el historial de autorizaciones pasadas
        // que referencian a esta institución.
        // El valor por defecto es true (activa al momento del alta).
        [Display(Name = "Activo")]
        public bool EsActivo { get; set; } = true;
    }
}
