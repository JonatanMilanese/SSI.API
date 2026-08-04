// DTO de ACTUALIZACIÓN de la relación Prestador–Prestación.
// Se usa como body del request PUT /api/prestadores-prestaciones/{id}.
// Diferencia con PrestadorPrestacionCreateDto: EsActivo no tiene valor por defecto.
// Esto obliga al cliente a enviar explícitamente el estado deseado.
// El Id de la relación viene en la URL, no en el body.
// Caso de uso: revocar o restablecer el permiso de un prestador para una prestación específica.
using System.ComponentModel.DataAnnotations;

namespace SSI.API.DTOs.PrestadoresPrestaciones
{
    public class PrestadorPrestacionUpdateDto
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

        // Estado del vínculo. El cliente debe enviar explícitamente true o false.
        // false = el prestador ya no puede solicitar autorizaciones para esta prestación (baja lógica del vínculo).
        public bool EsActivo { get; set; }
    }
}
