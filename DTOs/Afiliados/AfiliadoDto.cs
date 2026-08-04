// DTO de RESPUESTA/SALIDA de Afiliado.
// Se devuelve en los endpoints GET /api/afiliados y GET /api/afiliados/{id}.
// Representa los datos del afiliado tal como los ve el cliente (sin campos internos sensibles
// como contraseñas o claves de auditoría de la BD).
// A diferencia de AfiliadoCreateDto, INCLUYE IdAfiliado y FechaBaja (datos de solo lectura).
namespace SSI.API.DTOs.Afiliados
{
    public class AfiliadoDto
    {
        // Clave primaria generada por la BD. El cliente la usa para futuras operaciones (PUT, DELETE).
        public int IdAfiliado { get; set; }

        // Número de afiliado único en la obra social.
        public string NumeroAfiliado { get; set; } = string.Empty;

        // Tipo de documento de identidad (ej: "DNI", "PASAPORTE").
        public string TipoDocumento { get; set; } = string.Empty;

        // Número del documento de identidad.
        public string NroDocumento { get; set; } = string.Empty;

        // Apellido del afiliado.
        public string Apellido { get; set; } = string.Empty;

        // Nombre/s del afiliado.
        public string Nombre { get; set; } = string.Empty;

        // Fecha de nacimiento. Puede ser null si no fue registrada.
        public DateTime? FechaNacimiento { get; set; }

        // Sexo biológico del afiliado.
        public string Sexo { get; set; } = string.Empty;

        // Localidad de residencia. Puede ser null si no fue registrada.
        public string? Localidad { get; set; }

        // Fecha en que el afiliado fue dado de alta en el sistema.
        public DateTime FechaAlta { get; set; }

        // Fecha de baja lógica. Null si el afiliado está activo. Se incluye para que
        // el frontend pueda mostrar cuándo y por qué fue dado de baja.
        public DateTime? FechaBaja { get; set; }

        // Indica si el afiliado está activo. false = dado de baja lógicamente.
        public bool EsActivo { get; set; }
    }
}