// DTO de CREACIÓN de la relación Prestador–Prestación.
// Se usa como body del request POST /api/prestadores-prestaciones.
// Registra que un prestador está habilitado para ofrecer una prestación médica específica.
// Esta es la segunda tabla intermedia (join table) de la arquitectura:
//   - PrestadorInstitucion: controla EN QUÉ instituciones trabaja el prestador.
//   - PrestadorPrestacion: controla QUÉ prestaciones puede solicitar el prestador.
// Ambas relaciones deben existir y estar activas para que el sistema acepte
// una solicitud de autorización de un prestador para una prestación en una institución.
using System.ComponentModel.DataAnnotations;

namespace SSI.API.DTOs.PrestadoresPrestaciones
{
    public class PrestadorPrestacionCreateDto
    {
        // FK al Prestador. [Range(1, MaxValue)] impide enviar 0 (no seleccionado).
        [Range(
            1,
            int.MaxValue,
            ErrorMessage =
                "Debe seleccionar un prestador válido.")]
        public int IdPrestador { get; set; }

        // FK a la Prestación médica. Misma validación que IdPrestador.
        [Range(
            1,
            int.MaxValue,
            ErrorMessage =
                "Debe seleccionar una prestación válida.")]
        public int IdPrestacion { get; set; }

        // Indica si el vínculo está activo al crearlo. Por defecto true.
        // Permite deshabilitar la relación sin eliminarla (baja lógica).
        public bool EsActivo { get; set; } = true;
    }
}
