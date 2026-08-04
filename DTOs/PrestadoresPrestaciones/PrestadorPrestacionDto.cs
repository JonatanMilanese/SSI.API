// DTO de RESPUESTA de la relación Prestador–Prestación.
// Se devuelve en GET /api/prestadores-prestaciones y GET /api/prestadores-prestaciones/{id}.
// Incluye datos desnormalizados de ambas entidades relacionadas para facilitar la lectura
// en el cliente sin necesitar llamadas adicionales.
// Nota: a diferencia de PrestadorInstitucionDto, aquí la entidad secundaria es una Prestación
// (servicio médico), por lo que la propiedad descriptiva es DescripcionPrestacion en lugar de Nombre.
namespace SSI.API.DTOs.PrestadoresPrestaciones
{
    public class PrestadorPrestacionDto
    {
        // Clave primaria de esta relación en la tabla PrestadorPrestacion.
        public int IdPrestadorPrestacion { get; set; }

        // FK al Prestador.
        public int IdPrestador { get; set; }

        // Código único del prestador (desnormalizado).
        public string CodigoPrestador { get; set; } =
            string.Empty;

        // Nombre completo o razón social del prestador (desnormalizado).
        public string NombrePrestador { get; set; } =
            string.Empty;

        // FK a la Prestación médica.
        public int IdPrestacion { get; set; }

        // Código único de la prestación (ej: "CONSULT-CARD") (desnormalizado).
        public string CodigoPrestacion { get; set; } =
            string.Empty;

        // Descripción legible de la prestación (ej: "Consulta cardiológica") (desnormalizada).
        // Nota: las Prestaciones usan Descripcion, no Nombre, como campo descriptivo.
        public string DescripcionPrestacion { get; set; } =
            string.Empty;

        // Indica si el vínculo prestador–prestación está activo.
        // Si es false, ese prestador no puede solicitar autorizaciones para esa prestación.
        public bool EsActivo { get; set; }
    }
}
