// DTO de ACTUALIZACIÓN de la asignación Afiliado-Plan.
// Se usa como body del request PUT /api/afiliados-planes/{id}.
// Diferencia con AfiliadoPlanCreateDto: FechaAlta no es nullable (ya debe existir al actualizar),
// y EsActivo no tiene valor por defecto (el cliente envía el estado actual).
using System.ComponentModel.DataAnnotations;

namespace SSI.API.DTOs.AfiliadosPlanes
{
    public class AfiliadoPlanUpdateDto
    {
        // Id del afiliado de la asignación. El servicio valida que exista y esté activo.
        [Range(
            1,
            int.MaxValue,
            ErrorMessage =
                "Debe seleccionar un afiliado válido.")]
        public int IdAfiliado { get; set; }

        // Id del plan de la asignación. El servicio valida que exista y esté activo.
        [Range(
            1,
            int.MaxValue,
            ErrorMessage =
                "Debe seleccionar un plan válido.")]
        public int IdPlan { get; set; }

        // Fecha de alta de la asignación. Es requerida al actualizar (no nullable).
        public DateTime FechaAlta { get; set; }

        // Fecha de fin del plan para este afiliado. Null = sigue vigente.
        public DateTime? FechaBaja { get; set; }

        // Estado activo/inactivo de la asignación. Permite desactivarla sin eliminarla.
        public bool EsActivo { get; set; }
    }
}
