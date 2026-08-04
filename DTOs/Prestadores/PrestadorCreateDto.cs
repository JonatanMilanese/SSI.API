// DTO de CREACIÓN de un Prestador médico.
// Se usa como body del request POST /api/prestadores.
// Un prestador es el profesional de salud que solicita autorizaciones para sus pacientes afiliados.
// Luego de crearlo, se le asignan instituciones (PrestadorInstitucion) y prestaciones (PrestadorPrestacion).
using System.ComponentModel.DataAnnotations;

namespace SSI.API.DTOs.Prestadores
{
    public class PrestadorCreateDto
    {
        // Código único del prestador en el sistema (ej: "PREST001"). Máximo 20 caracteres.
        [Required(ErrorMessage = "El código es obligatorio.")]
        [StringLength(20)]
        public string Codigo { get; set; } = string.Empty;

        // Nombre completo o razón social del prestador. Máximo 150 caracteres.
        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [StringLength(150)]
        public string Nombre { get; set; } = string.Empty;

        // CUIT del prestador para identificación tributaria (ej: "20-30123456-7"). Máximo 20 caracteres.
        [Required(ErrorMessage = "El CUIT es obligatorio.")]
        [StringLength(20)]
        public string Cuit { get; set; } = string.Empty;

        // Número de matrícula profesional. Máximo 50 caracteres.
        [Required(ErrorMessage = "La matrícula es obligatoria.")]
        [StringLength(50)]
        public string Matricula { get; set; } = string.Empty;

        // Especialidad médica principal del prestador (ej: "Cardiología"). Máximo 100 caracteres.
        [Required(ErrorMessage = "La especialidad principal es obligatoria.")]
        [StringLength(100)]
        public string EspecialidadPrincipal { get; set; } = string.Empty;

        // Correo electrónico de contacto del prestador. Obligatorio con validación de formato.
        [Required(ErrorMessage = "El correo electrónico es obligatorio.")]
        [EmailAddress(ErrorMessage = "El correo electrónico no es válido.")]
        [StringLength(100)]
        public string Email { get; set; } = string.Empty;

        // Teléfono de contacto del prestador. Obligatorio. Máximo 20 caracteres.
        [Required(ErrorMessage = "El teléfono es obligatorio.")]
        [StringLength(20)]
        public string Telefono { get; set; } = string.Empty;

        // Dirección del consultorio o lugar de trabajo del prestador. Obligatorio. Máximo 200 caracteres.
        [Required(ErrorMessage = "El domicilio es obligatorio.")]
        [StringLength(200)]
        public string Domicilio { get; set; } = string.Empty;

        // Ciudad o localidad donde trabaja el prestador. Opcional. Máximo 100 caracteres.
        [StringLength(100)]
        public string? Localidad { get; set; }

        // Si el prestador está activo al darlo de alta. Por defecto true.
        public bool EsActivo { get; set; } = true;

        // Fecha de alta del prestador en el sistema. Si null, el servicio asigna la fecha actual.
        public DateTime? FechaAlta { get; set; }
    }
}