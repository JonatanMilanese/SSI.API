// DTO de CREACIÓN de Afiliado.
// Se usa como body del request POST /api/afiliados.
// Contiene los campos que el cliente envía para dar de alta un afiliado.
// IMPORTANTE: No tiene Id (lo genera la BD) ni FechaBaja (no aplica en el alta).
// Las anotaciones [Required] y [StringLength] son validadas automáticamente por ASP.NET Core
// antes de llegar al controller, devolviendo 400 Bad Request si no se cumplen.
using System.ComponentModel.DataAnnotations;

namespace SSI.API.DTOs.Afiliados
{
    public class AfiliadoCreateDto
    {
        // Identificador único del afiliado en la obra social (ej: "0001234567"). Máximo 30 caracteres.
        [Required(ErrorMessage = "El número de afiliado es obligatorio.")]
        [StringLength(30)]
        public string NumeroAfiliado { get; set; } = string.Empty;

        // Tipo de documento de identidad (ej: "DNI", "PASAPORTE", "CE"). Máximo 10 caracteres.
        [Required(ErrorMessage = "El tipo de documento es obligatorio.")]
        [StringLength(10)]
        public string TipoDocumento { get; set; } = string.Empty;

        // Número del documento sin puntos ni espacios (ej: "30123456"). Máximo 20 caracteres.
        [Required(ErrorMessage = "El número de documento es obligatorio.")]
        [StringLength(20)]
        public string NroDocumento { get; set; } = string.Empty;

        // Apellido del afiliado. Máximo 50 caracteres.
        [Required(ErrorMessage = "El apellido es obligatorio.")]
        [StringLength(50)]
        public string Apellido { get; set; } = string.Empty;

        // Nombre/s del afiliado. Máximo 50 caracteres.
        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [StringLength(50)]
        public string Nombre { get; set; } = string.Empty;

        // Fecha de nacimiento. Opcional (puede no conocerse al momento del alta).
        public DateTime? FechaNacimiento { get; set; }

        // Sexo biológico del afiliado (ej: "M", "F", "X"). Máximo 10 caracteres.
        [Required(ErrorMessage = "El sexo es obligatorio.")]
        [StringLength(10)]
        public string Sexo { get; set; } = string.Empty;

        // Ciudad o localidad de residencia. Opcional. Máximo 100 caracteres.
        [StringLength(100)]
        public string? Localidad { get; set; }

        // Fecha de alta en la obra social. Si no se envía, el servicio asigna la fecha actual.
        public DateTime? FechaAlta { get; set; }

        // Si el afiliado está activo al momento del alta. Por defecto true.
        public bool EsActivo { get; set; } = true;
    }
}