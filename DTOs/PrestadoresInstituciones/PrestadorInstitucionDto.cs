// DTO de RESPUESTA de la relación Prestador–Institución.
// Se devuelve en GET /api/prestadores-instituciones y GET /api/prestadores-instituciones/{id}.
// Incluye datos desnormalizados del prestador y de la institución para evitar joins adicionales
// desde el cliente: en lugar de devolver solo las FKs, se incluyen Codigo y Nombre de cada entidad.
// Esto es el patrón DTO de respuesta enriquecida: la BD hace el JOIN, el DTO lo aplana.
namespace SSI.API.DTOs.PrestadoresInstituciones
{
    public class PrestadorInstitucionDto
    {
        // Clave primaria de esta relación en la tabla PrestadorInstitucion.
        public int IdPrestadorInstitucion { get; set; }

        // FK al Prestador (referencia a la tabla Prestador).
        public int IdPrestador { get; set; }

        // Código único del prestador (desnormalizado para lectura rápida sin JOIN adicional).
        public string CodigoPrestador { get; set; } =
            string.Empty;

        // Nombre completo o razón social del prestador (desnormalizado).
        public string NombrePrestador { get; set; } =
            string.Empty;

        // FK a la Institución médica.
        public int IdInstitucion { get; set; }

        // Código único de la institución (desnormalizado).
        public string CodigoInstitucion { get; set; } =
            string.Empty;

        // Nombre de la institución médica (desnormalizado).
        public string NombreInstitucion { get; set; } =
            string.Empty;

        // Indica si el vínculo prestador–institución está activo.
        // Si es false, el prestador no puede operar en esa institución (baja lógica del vínculo).
        public bool EsActivo { get; set; }
    }
}
