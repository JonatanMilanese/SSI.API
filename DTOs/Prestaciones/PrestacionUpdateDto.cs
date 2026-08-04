// DTO de ACTUALIZACIÓN de una Prestación médica.
// Se usa como body del request PUT /api/prestaciones/{id}.
// Igual que PrestacionCreateDto pero EsActivo no tiene valor por defecto
// (permite desactivar la prestación vía update).
using System.ComponentModel.DataAnnotations;

namespace SSI.API.DTOs.Prestaciones
{
    public class PrestacionUpdateDto
    {
        // Código único de la prestación. El servicio valida que no lo use otra prestación.
        [Required(ErrorMessage = "El código es obligatorio.")]
        [StringLength(20)]
        public string Codigo { get; set; } = string.Empty;

        // Descripción de la prestación. Máximo 200 caracteres.
        [Required(ErrorMessage = "La descripción es obligatoria.")]
        [StringLength(200)]
        public string Descripcion { get; set; } = string.Empty;

        // Tipo o categoría de la prestación. Máximo 50 caracteres.
        [Required(ErrorMessage = "El tipo es obligatorio.")]
        [StringLength(50)]
        public string Tipo { get; set; } = string.Empty;

        // Límite anual de usos por afiliado. 0 = sin límite.
        [Range(0, int.MaxValue,
            ErrorMessage = "El tope anual no puede ser negativo.")]
        public int TopeAnual { get; set; }

        // Importe base para cálculo de coseguros. 0 si no aplica.
        [Range(0, double.MaxValue,
            ErrorMessage = "El importe base no puede ser negativo.")]
        public decimal ImporteBase { get; set; }

        // Si requiere presupuesto del prestador al solicitar autorización.
        public bool EsPorPresupuesto { get; set; }

        // Estado activo/inactivo. Permite desactivar sin eliminar.
        public bool EsActivo { get; set; }
    }
}