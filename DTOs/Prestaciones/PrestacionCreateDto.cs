// DTO de CREACIÓN de una Prestación médica.
// Se usa como body del request POST /api/prestaciones.
// El catálogo de prestaciones define todos los servicios médicos que la obra social puede autorizar.
using System.ComponentModel.DataAnnotations;

namespace SSI.API.DTOs.Prestaciones
{
    public class PrestacionCreateDto
    {
        // Código único de la prestación (ej: "CONSULT-CARD"). Máximo 20 caracteres.
        [Required(ErrorMessage = "El código es obligatorio.")]
        [StringLength(20)]
        public string Codigo { get; set; } = string.Empty;

        // Descripción legible de la prestación (ej: "Consulta cardiológica"). Máximo 200 caracteres.
        [Required(ErrorMessage = "La descripción es obligatoria.")]
        [StringLength(200)]
        public string Descripcion { get; set; } = string.Empty;

        // Tipo o categoría de la prestación (ej: "Consulta", "Práctica", "Internación"). Máximo 50 caracteres.
        [Required(ErrorMessage = "El tipo es obligatorio.")]
        [StringLength(50)]
        public string Tipo { get; set; } = string.Empty;

        // Límite anual de usos de esta prestación por afiliado.
        // 0 = sin límite. El sistema controla esto en IAutorizacionRepository.ObtenerUsoAnualAsync.
        [Range(0, int.MaxValue,
            ErrorMessage = "El tope anual no puede ser negativo.")]
        public int TopeAnual { get; set; }

        // Importe base de la prestación para calcular coseguros. 0 si no aplica valor económico.
        [Range(0, double.MaxValue,
            ErrorMessage = "El importe base no puede ser negativo.")]
        public decimal ImporteBase { get; set; }

        // Si la prestación requiere que el prestador adjunte un presupuesto al solicitar la autorización.
        // true = requiere ImportePresupuesto en AutorizacionItemCreateDto.
        public bool EsPorPresupuesto { get; set; }

        // Si la prestación está activa al darla de alta. Por defecto true.
        public bool EsActivo { get; set; } = true;
    }
}