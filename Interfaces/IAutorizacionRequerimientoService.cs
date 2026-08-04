// CONTRATO del servicio de Requerimientos de Autorización.
// Gestiona la lógica de negocio del ciclo requerimiento-respuesta entre auditor y prestador.
// Aplica control de acceso por rol: un Prestador solo puede ver sus propios requerimientos.
// Implementado por: AutorizacionRequerimientoService (carpeta Services/).
// Registrado en Program.cs con: AddScoped<IAutorizacionRequerimientoService, AutorizacionRequerimientoService>()
using SSI.API.DTOs.AutorizacionRequerimientos;

namespace SSI.API.Interfaces
{
    public interface
        IAutorizacionRequerimientoService
    {
        // Lista todos los requerimientos de una autorización, validando que el usuario tenga permiso.
        // idUsuario y rol controlan si el usuario puede ver los requerimientos (ej: solo sus autorizaciones).
        // Devuelve la lista de DTOs o un mensaje de error si no tiene acceso.
        Task<(
            List<AutorizacionRequerimientoDto>?
                Requerimientos,
            string? Error)>
            ObtenerPorAutorizacionAsync(
                int idAutorizacion,
                string idUsuario,
                string rol);

        // Obtiene un requerimiento puntual validando permisos por rol.
        // Un Prestador no puede ver requerimientos de autorizaciones de otro prestador.
        Task<(
            AutorizacionRequerimientoDto?
                Requerimiento,
            string? Error)>
            ObtenerPorIdAsync(
                int id,
                string idUsuario,
                string rol);

        // Crea un requerimiento (rol Auditor). Valida que la autorización esté en estado que lo permita.
        // idUsuario identifica al auditor que genera el requerimiento.
        Task<(
            AutorizacionRequerimientoDto?
                Requerimiento,
            string? Error)>
            CrearAsync(
                AutorizacionRequerimientoCreateDto dto,
                string idUsuario);

        // El prestador responde al requerimiento aportando información clínica y diagnóstico CIE-10.
        // Cambia el estado del requerimiento a "Respondido" y actualiza la autorización.
        Task<(
            AutorizacionRequerimientoDto?
                Requerimiento,
            string? Error)>
            ResponderAsync(
                int id,
                AutorizacionRequerimientoRespuestaDto dto,
                string idUsuario);
    }
}
