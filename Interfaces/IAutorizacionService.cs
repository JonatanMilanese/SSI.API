// CONTRATO del servicio de Autorizaciones.
// Es el servicio más importante del sistema SSI: concentra toda la lógica del ciclo de vida
// de una autorización médica (crear, autorizar, rechazar, anular, cambiar plan).
// También aplica control de acceso por rol: Prestador solo ve sus autorizaciones, Auditor ve todas.
// Implementado por: AutorizacionService (carpeta Services/).
// Registrado en Program.cs con: AddScoped<IAutorizacionService, AutorizacionService>()
using SSI.API.DTOs.Autorizaciones;
using SSI.API.DTOs.Common;

namespace SSI.API.Interfaces
{
    public interface IAutorizacionService
    {
        // Lista autorizaciones paginadas filtrando por rol: Prestador ve solo las suyas,
        // Afiliado ve solo las propias, Auditor y Admin ven todas.
        // Devuelve resúmenes (AutorizacionResumenDto) para la grilla, no el detalle completo.
        Task<(
            PagedResponseDto<
                AutorizacionResumenDto>? Resultado,
            string? Error)>
            ObtenerPaginadoAsync(
                int pagina,
                int tamanioPagina,
                string? buscar,
                string? estado,
                string idUsuario,
                string rol);

        // Obtiene el detalle completo de una autorización, validando que el usuario tenga acceso.
        // Un Prestador no puede ver autorizaciones de otro prestador.
        Task<(
            AutorizacionDto? Autorizacion,
            string? Error)>
            ObtenerPorIdAsync(
                int id,
                string idUsuario,
                string rol);

        // Crea una solicitud de autorización con una o más prestaciones.
        // Valida: afiliado activo, prestador habilitado, prestaciones dentro del tope anual,
        // relación prestador-institución y prestador-prestación activa.
        // Puede autorizar automáticamente si cumple todos los requisitos.
        Task<(
            AutorizacionSolicitudResultadoDto?
                Resultado,
            string? Error)>
            CrearSolicitudAsync(
                AutorizacionSolicitudCreateDto dto,
                string idUsuario,
                string rol);

        // El auditor aprueba manualmente una autorización que estaba Pendiente o Requerida.
        // Registra el Id del auditor y la observación opcional.
        Task<(
            AutorizacionDto? Autorizacion,
            string? Error)>
            AutorizarAsync(
                int id,
                AutorizacionAutorizarDto dto,
                string idUsuario);

        // El auditor rechaza una autorización indicando el motivo (obligatorio).
        // Cambia el estado a "Rechazada".
        Task<(
            AutorizacionDto? Autorizacion,
            string? Error)>
            RechazarAsync(
                int id,
                AutorizacionRechazarDto dto,
                string idUsuario);

        // El auditor cambia el plan que se aplicará a la autorización.
        // Útil cuando el afiliado tiene varios planes y el auditor selecciona el más adecuado.
        Task<(
            AutorizacionDto? Autorizacion,
            string? Error)>
            CambiarPlanAsync(
                int id,
                AutorizacionCambiarPlanDto dto,
                string idUsuario);

        // Anula una autorización ya creada. Requiere motivo obligatorio.
        // El rol determina quién puede anular: un Prestador puede anular solo sus solicitudes,
        // un Auditor/Admin puede anular cualquiera.
        Task<(
            AutorizacionDto? Autorizacion,
            string? Error)>
            AnularAsync(
                int id,
                AutorizacionAnularDto dto,
                string idUsuario,
                string rol);
    }
}
