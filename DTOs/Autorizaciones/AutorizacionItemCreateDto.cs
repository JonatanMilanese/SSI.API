// DTO que representa UN ÍTEM (prestación) dentro de una solicitud de autorización.
// Se usa dentro de AutorizacionSolicitudCreateDto como elemento de la lista Prestaciones[].
// Una solicitud puede tener múltiples ítems; cada uno genera una autorización independiente.
// Ej: una solicitud puede incluir "Consulta cardiológica x1" + "Ecocardiograma x1".
using System.ComponentModel.DataAnnotations;

namespace SSI.API.DTOs.Autorizaciones
{
    public class AutorizacionItemCreateDto
    {
        // Id de la prestación médica que se solicita. El servicio valida que exista y esté activa,
        // y que el prestador esté habilitado para realizarla.
        [Range(
            1,
            int.MaxValue,
            ErrorMessage =
                "Debe seleccionar una prestación válida.")]
        public int IdPrestacion { get; set; }

        // Cantidad de unidades/sesiones de la prestación. Mínimo 1, valor por defecto 1.
        // El servicio controla que la cantidad + los usos previos no superen el tope anual.
        [Range(
            1,
            int.MaxValue,
            ErrorMessage =
                "La cantidad debe ser mayor que cero.")]
        public int Cantidad { get; set; } = 1;

        // Importe del presupuesto del prestador. Requerido solo si la prestación EsPorPresupuesto=true.
        // Debe ser mayor a 0.01 si se envía. Null si la prestación no requiere presupuesto.
        [Range(
            0.01,
            double.MaxValue,
            ErrorMessage =
                "El importe del presupuesto debe ser mayor que cero.")]
        public decimal? ImportePresupuesto { get; set; }
    }
}
