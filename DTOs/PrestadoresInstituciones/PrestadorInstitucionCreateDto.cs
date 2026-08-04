// DTO de CREACIÓN de la relación Prestador–Institución.
// Se usa como body del request POST /api/prestadores-instituciones.
// Registra que un prestador está habilitado para operar en una institución médica.
// Esta es una tabla intermedia (join table) de la relación muchos-a-muchos entre
// Prestador e Institución: un prestador puede trabajar en varias instituciones,
// y una institución puede tener varios prestadores.
// Solo se envían las FKs (IdPrestador e IdInstitucion); el servicio valida
// que ambos existan y que la combinación no esté ya registrada.
using System.ComponentModel.DataAnnotations;

namespace SSI.API.DTOs.PrestadoresInstituciones
{
    public class PrestadorInstitucionCreateDto
    {
        // FK al Prestador. [Range(1, MaxValue)] garantiza que no se envíe 0 (valor por defecto de int),
        // lo que significaría que no se seleccionó ningún prestador.
        [Range(
            1,
            int.MaxValue,
            ErrorMessage =
                "Debe seleccionar un prestador válido.")]
        public int IdPrestador { get; set; }

        // FK a la Institución médica. Misma lógica que IdPrestador: valor mínimo 1.
        [Range(
            1,
            int.MaxValue,
            ErrorMessage =
                "Debe seleccionar una institución válida.")]
        public int IdInstitucion { get; set; }

        // Indica si la relación está activa. Por defecto true al crear el vínculo.
        // Permite desactivar la asociación sin eliminarla (baja lógica).
        public bool EsActivo { get; set; } = true;
    }
}