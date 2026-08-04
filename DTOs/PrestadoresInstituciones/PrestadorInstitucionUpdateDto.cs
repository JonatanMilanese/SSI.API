// DTO de ACTUALIZACIÓN de la relación Prestador–Institución.
// Se usa como body del request PUT /api/prestadores-instituciones/{id}.
// Diferencia con PrestadorInstitucionCreateDto: EsActivo no tiene valor por defecto (false by default),
// lo que permite desactivar el vínculo enviando EsActivo=false.
// El Id de la relación viene en la URL, no en el body.
// Caso de uso típico: deshabilitar a un prestador de una institución sin eliminar el registro.
using System.ComponentModel.DataAnnotations;

namespace SSI.API.DTOs.PrestadoresInstituciones
{
    public class PrestadorInstitucionUpdateDto
    {
        // FK al Prestador. [Range(1, MaxValue)] garantiza que no se envíe 0 (valor por defecto de int).
        [Range(
            1,
            int.MaxValue,
            ErrorMessage =
                "Debe seleccionar un prestador válido.")]
        public int IdPrestador { get; set; }

        // FK a la Institución. Misma validación que IdPrestador.
        [Range(
            1,
            int.MaxValue,
            ErrorMessage =
                "Debe seleccionar una institución válida.")]
        public int IdInstitucion { get; set; }

        // Estado del vínculo. Sin valor por defecto: el cliente debe enviar explícitamente
        // true (activar) o false (desactivar). Permite gestionar la baja lógica del vínculo.
        public bool EsActivo { get; set; }
    }
}
