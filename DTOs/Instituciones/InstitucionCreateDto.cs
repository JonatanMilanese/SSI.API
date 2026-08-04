// DTO de CREACIÓN de una Institución médica.
// Se usa como body del request POST /api/instituciones.
// Una institución es el establecimiento donde el prestador realiza las prestaciones.
using System.ComponentModel.DataAnnotations;

namespace SSI.API.DTOs.Instituciones
{
    public class InstitucionCreateDto
    {
        // Código único de la institución (ej: "CLI001"). Máximo 20 caracteres.
        [Required(ErrorMessage = "El código es obligatorio.")]
        [StringLength(20)]
        public string Codigo { get; set; } = string.Empty;

        // Nombre de la institución (ej: "Clínica del Sol"). Máximo 150 caracteres.
        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [StringLength(150)]
        public string Nombre { get; set; } = string.Empty;

        // Tipo de establecimiento (ej: "Clínica", "Sanatorio", "Hospital"). Opcional. Máximo 100 caracteres.
        [StringLength(100)]
        public string? TipoInstitucion { get; set; }

        // Ciudad o localidad donde está la institución. Opcional. Máximo 150 caracteres.
        [StringLength(150)]
        public string? Localidad { get; set; }

        // Dirección física de la institución. Opcional. Máximo 200 caracteres.
        [StringLength(200)]
        public string? Domicilio { get; set; }

        // Teléfono de contacto. Opcional. Máximo 30 caracteres (incluye código de área).
        [StringLength(30)]
        public string? Telefono { get; set; }

        // Correo electrónico de contacto. Opcional. Se valida el formato con [EmailAddress].
        [EmailAddress(ErrorMessage = "El correo electrónico no es válido.")]
        [StringLength(100)]
        public string? Email { get; set; }

        // Si la institución está activa al darla de alta. Por defecto true.
        public bool EsActivo { get; set; } = true;
    }
}