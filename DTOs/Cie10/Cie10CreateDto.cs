// DTO de CREACIÓN de un código CIE-10 (Clasificación Internacional de Enfermedades).
// Se usa como body del request POST /api/cie10.
// El catálogo CIE-10 es mantenido por el Administrador del sistema.
using System.ComponentModel.DataAnnotations;

namespace SSI.API.DTOs.Cie10
{
    public class Cie10CreateDto
    {
        // Código alfanumérico único del CIE-10 (ej: "J06.9", "I10"). Máximo 10 caracteres.
        // El servicio valida que no exista otro CIE-10 con el mismo código.
        [Required(ErrorMessage = "El código es obligatorio.")]
        [StringLength(
            10,
            ErrorMessage =
                "El código no puede superar los 10 caracteres.")]
        public string Codigo { get; set; } = string.Empty;

        // Descripción legible del diagnóstico (ej: "Infección aguda de las vías respiratorias superiores").
        // Máximo 250 caracteres.
        [Required(ErrorMessage = "La descripción es obligatoria.")]
        [StringLength(
            250,
            ErrorMessage =
                "La descripción no puede superar los 250 caracteres.")]
        public string Descripcion { get; set; } = string.Empty;

        // Capítulo o categoría del CIE-10 (ej: "Enfermedades del aparato respiratorio"). Opcional.
        // Permite agrupar y filtrar diagnósticos por área médica.
        [StringLength(
            100,
            ErrorMessage =
                "El capítulo no puede superar los 100 caracteres.")]
        public string? Capitulo { get; set; }

        // Si el código CIE-10 está activo al darlo de alta. Por defecto true.
        public bool EsActivo { get; set; } = true;
    }
}