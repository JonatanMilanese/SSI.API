// DTO de ACTUALIZACIÓN de un Prestador médico.
// Se usa como body del request PUT /api/prestadores/{id}.
// Diferencia con PrestadorCreateDto: incluye FechaAlta (no nullable), FechaBaja (para registrar baja)
// y EsActivo sin valor por defecto. El Id viene en la URL.
using System.ComponentModel.DataAnnotations;

namespace SSI.API.DTOs.Prestadores
{
    public class PrestadorUpdateDto
    {
        // Código único del prestador. El servicio valida que no lo use otro prestador.
        [Required(ErrorMessage = "El código es obligatorio.")]
        [StringLength(20)]
        public string Codigo { get; set; } = string.Empty;

        // Nombre completo o razón social del prestador. Máximo 150 caracteres.
        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [StringLength(150)]
        public string Nombre { get; set; } = string.Empty;

        // CUIT del prestador. Máximo 20 caracteres.
        [Required(ErrorMessage = "El CUIT es obligatorio.")]
        [StringLength(20)]
        public string Cuit { get; set; } = string.Empty;

        // Número de matrícula profesional. Máximo 50 caracteres.
        [Required(ErrorMessage = "La matrícula es obligatoria.")]
        [StringLength(50)]
        public string Matricula { get; set; } = string.Empty;

        // Especialidad médica principal. Máximo 100 caracteres.
        [Required(ErrorMessage = "La especialidad principal es obligatoria.")]
        [StringLength(100)]
        public string EspecialidadPrincipal { get; set; } = string.Empty;

        // Correo electrónico de contacto. Obligatorio con validación de formato.
        [Required(ErrorMessage = "El correo electrónico es obligatorio.")]
        [EmailAddress(ErrorMessage = "El correo electrónico no es válido.")]
        [StringLength(100)]
        public string Email { get; set; } = string.Empty;

        // Teléfono de contacto. Obligatorio. Máximo 20 caracteres.
        [Required(ErrorMessage = "El teléfono es obligatorio.")]
        [StringLength(20)]
        public string Telefono { get; set; } = string.Empty;

        // Dirección del consultorio. Obligatorio. Máximo 200 caracteres.
        [Required(ErrorMessage = "El domicilio es obligatorio.")]
        [StringLength(200)]
        public string Domicilio { get; set; } = string.Empty;

        // Localidad. Opcional. Máximo 100 caracteres.
        [StringLength(100)]
        public string? Localidad { get; set; }

        // Estado activo/inactivo. Permite cambiar el estado del prestador.
        public bool EsActivo { get; set; }

        // Fecha de alta en el sistema. Es requerida al actualizar (ya debe existir).
        public DateTime FechaAlta { get; set; }

        // Fecha de baja lógica. Null si el prestador sigue activo.
        public DateTime? FechaBaja { get; set; }
    }
}