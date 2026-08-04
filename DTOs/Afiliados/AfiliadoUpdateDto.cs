// DTO de ACTUALIZACIÓN de Afiliado.
// Se usa como body del request PUT /api/afiliados/{id}.
// Contiene todos los campos editables del afiliado. El Id viene en la URL, no en el body.
// Diferencia con AfiliadoCreateDto: incluye FechaAlta (editable), FechaBaja (puede registrarse manualmente)
// y EsActivo (puede cambiar el estado). En CreateDto, EsActivo es siempre true por defecto.
using System.ComponentModel.DataAnnotations;

namespace SSI.API.DTOs.Afiliados
{
    public class AfiliadoUpdateDto
    {
        // Número de afiliado único en la obra social. El servicio valida que no lo use otro afiliado.
        [Required(ErrorMessage = "El número de afiliado es obligatorio.")]
        [StringLength(30)]
        public string NumeroAfiliado { get; set; } = string.Empty;

        // Tipo de documento de identidad (ej: "DNI").
        [Required(ErrorMessage = "El tipo de documento es obligatorio.")]
        [StringLength(10)]
        public string TipoDocumento { get; set; } = string.Empty;

        // Número del documento de identidad.
        [Required(ErrorMessage = "El número de documento es obligatorio.")]
        [StringLength(20)]
        public string NroDocumento { get; set; } = string.Empty;

        // Apellido del afiliado.
        [Required(ErrorMessage = "El apellido es obligatorio.")]
        [StringLength(50)]
        public string Apellido { get; set; } = string.Empty;

        // Nombre/s del afiliado.
        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [StringLength(50)]
        public string Nombre { get; set; } = string.Empty;

        // Fecha de nacimiento. Opcional.
        public DateTime? FechaNacimiento { get; set; }

        // Sexo biológico del afiliado.
        [Required(ErrorMessage = "El sexo es obligatorio.")]
        [StringLength(10)]
        public string Sexo { get; set; } = string.Empty;

        // Localidad de residencia. Opcional.
        [StringLength(100)]
        public string? Localidad { get; set; }

        // Fecha de alta en la obra social. En el update es requerida (no nullable), ya debe existir.
        public DateTime FechaAlta { get; set; }

        // Fecha de baja lógica. Null si el afiliado sigue activo; se puede registrar manualmente.
        public DateTime? FechaBaja { get; set; }

        // Estado activo/inactivo del afiliado. Permite reactivar un afiliado dado de baja vía update.
        public bool EsActivo { get; set; }
    }
}
