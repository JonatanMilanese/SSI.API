// DTO de ACTUALIZACIÓN de una Institución médica.
// Se usa como body del request PUT /api/instituciones/{id}.
// Idéntico a InstitucionCreateDto excepto que EsActivo no tiene valor por defecto
// (permite desactivar la institución vía update) y el Id viene en la URL.
using System.ComponentModel.DataAnnotations;

namespace SSI.API.DTOs.Instituciones
{
    public class InstitucionUpdateDto
    {
        // Código único. El servicio valida que no lo use otra institución.
        [Required(ErrorMessage = "El código es obligatorio.")]
        [StringLength(20)]
        public string Codigo { get; set; } = string.Empty;

        // Nombre de la institución. Máximo 150 caracteres.
        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [StringLength(150)]
        public string Nombre { get; set; } = string.Empty;

        // Tipo de establecimiento. Opcional.
        [StringLength(100)]
        public string? TipoInstitucion { get; set; }

        // Localidad. Opcional.
        [StringLength(150)]
        public string? Localidad { get; set; }

        // Dirección física. Opcional.
        [StringLength(200)]
        public string? Domicilio { get; set; }

        // Teléfono de contacto. Opcional.
        [StringLength(30)]
        public string? Telefono { get; set; }

        // Correo electrónico. Opcional con validación de formato.
        [EmailAddress(ErrorMessage = "El correo electrónico no es válido.")]
        [StringLength(100)]
        public string? Email { get; set; }

        // Estado activo/inactivo. Permite desactivar la institución sin eliminarla.
        public bool EsActivo { get; set; }
    }
}