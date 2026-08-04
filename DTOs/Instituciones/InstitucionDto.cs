// DTO de RESPUESTA de una Institución médica.
// Se devuelve en GET /api/instituciones y GET /api/instituciones/{id}.
// También es referenciado (con datos desnormalizados) desde AutorizacionDto.
namespace SSI.API.DTOs.Instituciones
{
    public class InstitucionDto
    {
        // Clave primaria de la institución en la BD.
        public int IdInstitucion { get; set; }

        // Código único de la institución (ej: "CLI001").
        public string Codigo { get; set; } = string.Empty;

        // Nombre de la institución (ej: "Clínica del Sol").
        public string Nombre { get; set; } = string.Empty;

        // Tipo de establecimiento. Null si no fue registrado.
        public string? TipoInstitucion { get; set; }

        // Ciudad o localidad de la institución. Null si no fue registrada.
        public string? Localidad { get; set; }

        // Dirección física. Null si no fue registrada.
        public string? Domicilio { get; set; }

        // Teléfono de contacto. Null si no fue registrado.
        public string? Telefono { get; set; }

        // Correo electrónico de contacto. Null si no fue registrado.
        public string? Email { get; set; }

        // Indica si la institución está activa (puede usarse en nuevas autorizaciones).
        public bool EsActivo { get; set; }
    }
}