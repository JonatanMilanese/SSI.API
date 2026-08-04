using System;
using System.ComponentModel.DataAnnotations;

namespace SSI.API.Models
{
    // ─────────────────────────────────────────────────────────────────────────
    // MODELO: Prestador
    // Representa a un médico, profesional de salud o efector que puede
    // realizar prestaciones médicas dentro del sistema SSI.
    // Un Prestador puede atender en una o varias instituciones y estar
    // habilitado para ejecutar determinadas prestaciones (ver tablas
    // PrestadorInstitucion y PrestadorPrestacion).
    // ─────────────────────────────────────────────────────────────────────────
    public class Prestador
    {
        // Clave primaria autogenerada por la base de datos (IDENTITY).
        [Key]
        public int IdPrestador { get; set; }

        // Código alfanumérico único que identifica al prestador dentro del
        // padrón de la obra social. Se usa, por ejemplo, para buscarlo
        // rápidamente en la interfaz sin conocer su nombre completo.
        [Required]
        [StringLength(20)]
        [Display(Name = "Código")]
        public string Codigo { get; set; }

        // Nombre completo del médico o razón social si es una persona jurídica
        // (p. ej., una sociedad de médicos asociados).
        [Required]
        [StringLength(150)]
        [Display(Name = "Nombre / Razón Social")]
        public string Nombre { get; set; }

        // CUIT (Clave Única de Identificación Tributaria) del prestador.
        // Es el número fiscal argentino que lo identifica ante la AFIP.
        // Necesario para liquidaciones y facturación de honorarios.
        [StringLength(20)]
        [Display(Name = "CUIT")]
        public string Cuit { get; set; }

        // Matrícula profesional habilitante otorgada por el colegio médico
        // correspondiente (p. ej., matrícula nacional o provincial).
        // Permite verificar que el profesional está legalmente autorizado
        // para ejercer la medicina.
        [StringLength(50)]
        [Display(Name = "Matrícula")]
        public string Matricula { get; set; }

        // Especialidad médica principal del prestador (p. ej., Cardiología,
        // Pediatría, Traumatología). Se almacena como texto libre para
        // permitir cualquier especialidad sin necesidad de una tabla maestra
        // adicional en esta versión del sistema.
        [StringLength(100)]
        [Display(Name = "Especialidad principal")]
        public string EspecialidadPrincipal { get; set; }

        // Correo electrónico de contacto del prestador. El atributo
        // [EmailAddress] valida automáticamente el formato antes de persistir.
        [StringLength(100)]
        [EmailAddress]
        [Display(Name = "Email")]
        public string Email { get; set; }

        // Número de teléfono de contacto (fijo o celular).
        [StringLength(20)]
        [Display(Name = "Teléfono")]
        public string Telefono { get; set; }

        // Dirección física del consultorio o lugar de atención principal.
        [StringLength(200)]
        [Display(Name = "Domicilio")]
        public string Domicilio { get; set; }

        // Ciudad o localidad donde se encuentra el prestador.
        // Es nullable (string?) porque puede no informarse en el alta inicial.
        [StringLength(100)]
        public string? Localidad { get; set; }

        // ── BAJA LÓGICA ───────────────────────────────────────────────────
        // En lugar de borrar físicamente al prestador de la base de datos
        // (lo que rompería el historial de autorizaciones previas), se usa
        // una marca lógica: EsActivo = false indica que el prestador fue
        // dado de baja y ya no puede recibir nuevas autorizaciones.
        // El valor por defecto es true (activo al momento del alta).
        [Display(Name = "Activo")]
        public bool EsActivo { get; set; } = true;

        // Fecha en que el prestador fue incorporado al sistema.
        // Se inicializa automáticamente con la fecha y hora del servidor al
        // momento de crear el registro (DateTime.Now).
        [Display(Name = "Fecha de alta")]
        [DataType(DataType.Date)]
        public DateTime FechaAlta { get; set; } = DateTime.Now;

        // Fecha en que el prestador fue dado de baja lógica.
        // Es nullable (DateTime?) porque mientras el prestador esté activo
        // este campo permanece en null; solo se completa al desactivarlo.
        [Display(Name = "Fecha de baja")]
        [DataType(DataType.Date)]
        public DateTime? FechaBaja { get; set; }
    }
}
