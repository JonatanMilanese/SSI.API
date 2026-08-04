// CONTRATO del repositorio de Autorizaciones.
// Es el repositorio más complejo del sistema: concentra todas las consultas a BD
// necesarias para procesar una solicitud de autorización médica.
// Implementado por: AutorizacionRepository (carpeta Repositories/).
// Registrado en Program.cs con: AddScoped<IAutorizacionRepository, AutorizacionRepository>()
using SSI.API.Models;

namespace SSI.API.Interfaces
{
    public interface IAutorizacionRepository
    {
        // Lista autorizaciones paginadas. Filtra por estado (Pendiente/Autorizada/etc),
        // y opcionalmente por afiliado o prestador (para que cada rol solo vea "sus" autorizaciones).
        Task<(
            List<Autorizacion> Items,
            int TotalRegistros)>
            ObtenerPaginadoAsync(
                int pagina,
                int tamanioPagina,
                string? buscar,
                string? estado,
                int? idAfiliado,
                int? idPrestador);

        // Obtiene una autorización completa por Id. Devuelve null si no existe.
        Task<Autorizacion?> ObtenerPorIdAsync(
            int id);

        // Obtiene el usuario (ApplicationUser de Identity) que realiza la operación.
        // Se usa para registrar quién creó o procesó cada autorización.
        Task<ApplicationUser?> ObtenerUsuarioAsync(
            string idUsuario);

        // Verifica que el afiliado exista y esté activo antes de crear una autorización.
        Task<Afiliado?> ObtenerAfiliadoActivoAsync(
            int idAfiliado);

        // Verifica que el prestador exista y esté activo antes de crear una autorización.
        Task<Prestador?> ObtenerPrestadorActivoAsync(
            int idPrestador);

        // Verifica que la institución exista y esté activa (la institución es opcional en la solicitud).
        Task<Institucion?> ObtenerInstitucionActivaAsync(
            int idInstitucion);

        // Verifica que el código CIE-10 (diagnóstico internacional) exista y esté activo.
        Task<Cie10?> ObtenerCie10ActivoAsync(
            int idCie10);

        // Obtiene el plan con mayor beneficio que tiene el afiliado vigente a una fecha dada.
        // Se usa para determinar automáticamente qué plan aplicar a la autorización.
        Task<AfiliadoPlan?>
            ObtenerPlanMasBeneficiosoAsync(
                int idAfiliado,
                DateTime fecha);

        // Verifica que un plan específico esté activo (cuando el auditor cambia el plan).
        Task<Plan?> ObtenerPlanActivoAsync(
            int idPlan);

        // Verifica que la prestación médica solicitada exista y esté activa.
        Task<Prestacion?>
            ObtenerPrestacionActivaAsync(
                int idPrestacion);

        // Verifica que el prestador esté habilitado a trabajar en esa institución.
        // Controla la relación en la tabla PrestadorInstitucion.
        Task<bool>
            ExistePrestadorInstitucionActivaAsync(
                int idPrestador,
                int idInstitucion);

        // Verifica que el prestador esté habilitado para realizar esa prestación médica.
        // Controla la relación en la tabla PrestadorPrestacion.
        Task<bool>
            ExistePrestadorPrestacionActivaAsync(
                int idPrestador,
                int idPrestacion);

        // Consulta cuántas veces usó el afiliado esa prestación en el año indicado.
        // Se usa para controlar el tope anual de prestaciones (ej: 2 consultas por año).
        Task<int> ObtenerUsoAnualAsync(
            int idAfiliado,
            int idPrestacion,
            int anio);

        // Registra el consumo de una prestación por el afiliado en el mes/año dado.
        // Incrementa el contador para el control de topes anuales.
        Task RegistrarUsoAsync(
            int idAfiliado,
            int idPrestacion,
            int anio,
            int mes,
            int cantidad);

        // Inserta en la BD la lista de autorizaciones que conforman una solicitud.
        // Una solicitud puede tener múltiples autorizaciones (una por cada prestación).
        Task<List<Autorizacion>>
            CrearSolicitudAsync(
                List<Autorizacion> autorizaciones);

        // Persiste los cambios sobre una autorización (rechazar, anular, cambiar plan, etc).
        Task ActualizarAsync(
            Autorizacion autorizacion);

        // Autoriza manualmente una autorización que no pudo ser aprobada automáticamente.
        // Se diferencia de ActualizarAsync porque puede incluir lógica específica del estado.
        Task AutorizarManualAsync(
            Autorizacion autorizacion);
    }
}
