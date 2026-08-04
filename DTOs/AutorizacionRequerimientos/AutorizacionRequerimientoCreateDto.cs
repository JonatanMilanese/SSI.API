// DTO de CREACIÓN de un Requerimiento de Autorización.
// Lo usa el AUDITOR cuando necesita más información clínica antes de aprobar una autorización.
// Se usa como body del request POST /api/autorizacion-requerimientos.
// Al crear el requerimiento, el estado de la autorización pasa a "Requerido".
using System.ComponentModel.DataAnnotations;

namespace SSI.API.DTOs.AutorizacionRequerimientos
{
    public class AutorizacionRequerimientoCreateDto
    {
        // Id de la autorización sobre la que se crea el requerimiento.
        // El servicio valida que la autorización exista y esté en estado "Pendiente" o similar.
        [Range(
            1,
            int.MaxValue,
            ErrorMessage =
                "Debe indicar una autorización válida.")]
        public int IdAutorizacion { get; set; }

        // Texto descriptivo del requerimiento (ej: "Adjuntar historia clínica del último año").
        // El auditor explica qué información necesita del prestador. Máximo 1000 caracteres.
        [Required(
            ErrorMessage =
                "Debe indicar qué información necesita ampliar.")]
        [StringLength(
            1000,
            ErrorMessage =
                "El requerimiento no puede superar los 1000 caracteres.")]
        public string DetalleRequerimiento { get; set; } =
            string.Empty;
    }
}
