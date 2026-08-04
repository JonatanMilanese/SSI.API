// DTO de RESPUESTA de un Prestador médico.
// Se devuelve en GET /api/prestadores y GET /api/prestadores/{id}.
// También referenciado (con datos desnormalizados) en AutorizacionDto, PrestadorInstitucionDto,
// PrestadorPrestacionDto y en el token JWT (IdPrestador).
namespace SSI.API.DTOs.Prestadores
{
    public class PrestadorDto
    {
        // Clave primaria del prestador en la BD.
        public int IdPrestador { get; set; }

        // Código único del prestador (ej: "PREST001").
        public string Codigo { get; set; } = string.Empty;

        // Nombre completo o razón social del prestador.
        public string Nombre { get; set; } = string.Empty;

        // CUIT del prestador.
        public string Cuit { get; set; } = string.Empty;

        // Número de matrícula profesional.
        public string Matricula { get; set; } = string.Empty;

        // Especialidad médica principal (ej: "Cardiología").
        public string EspecialidadPrincipal { get; set; } = string.Empty;

        // Correo electrónico de contacto.
        public string Email { get; set; } = string.Empty;

        // Teléfono de contacto.
        public string Telefono { get; set; } = string.Empty;

        // Dirección del consultorio o lugar de trabajo.
        public string Domicilio { get; set; } = string.Empty;

        // Localidad. Null si no fue registrada.
        public string? Localidad { get; set; }

        // Indica si el prestador está activo en el sistema.
        public bool EsActivo { get; set; }

        // Fecha en que el prestador fue dado de alta en el sistema.
        public DateTime FechaAlta { get; set; }

        // Fecha de baja lógica. Null si el prestador está activo.
        public DateTime? FechaBaja { get; set; }
    }
}