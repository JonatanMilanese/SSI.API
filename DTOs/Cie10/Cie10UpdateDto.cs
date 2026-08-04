// DTO de ACTUALIZACIÓN de un código CIE-10.
// Se usa como body del request PUT /api/cie10/{id}.
// Idéntico a Cie10CreateDto excepto que EsActivo no tiene valor por defecto (el cliente envía el estado actual).
// El Id viene en la URL, no en el body.
using System.ComponentModel.DataAnnotations;

namespace SSI.API.DTOs.Cie10
{
    public class Cie10UpdateDto
    {
        // Código alfanumérico único. El servicio valida que no lo use otro registro (excluyendo el propio).
        [Required(ErrorMessage = "El código es obligatorio.")]
        [StringLength(
            10,
            ErrorMessage =
                "El código no puede superar los 10 caracteres.")]
        public string Codigo { get; set; } = string.Empty;

        // Descripción legible del diagnóstico. Máximo 250 caracteres.
        [Required(ErrorMessage = "La descripción es obligatoria.")]
        [StringLength(
            250,
            ErrorMessage =
                "La descripción no puede superar los 250 caracteres.")]
        public string Descripcion { get; set; } = string.Empty;

        // Capítulo o categoría. Opcional. Máximo 100 caracteres.
        [StringLength(
            100,
            ErrorMessage =
                "El capítulo no puede superar los 100 caracteres.")]
        public string? Capitulo { get; set; }

        // Estado activo/inactivo. Permite reactivar un CIE-10 previamente desactivado.
        public bool EsActivo { get; set; }
    }
}