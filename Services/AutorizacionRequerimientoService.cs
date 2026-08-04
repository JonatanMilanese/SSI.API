/*
 * ============================================================
 * AutorizacionRequerimientoService.cs
 * Servicio de Requerimientos de Ampliación de Historia Clínica
 * ============================================================
 *
 * Contexto del dominio:
 * Cuando un Auditor revisa una autorización de prestación médica puede
 * necesitar más información clínica del paciente. Para eso, crea un
 * "Requerimiento de Ampliación de Historia Clínica" dirigido al Prestador.
 *
 * Flujo completo:
 *   1. El Auditor crea un requerimiento sobre una autorización "En revisión".
 *      → El requerimiento queda en estado "Pendiente".
 *      → La autorización cambia a estado "Pendiente de ampliación".
 *
 *   2. El Prestador (y solo el de esa autorización) responde el requerimiento
 *      adjuntando información clínica y un diagnóstico CIE-10.
 *      → El requerimiento cambia a estado "Respondido".
 *      → La autorización vuelve a estado "En revisión" para que el Auditor continúe.
 *
 * Control de acceso:
 *   - Auditor: puede crear requerimientos y ver todos.
 *   - Empleado: solo puede consultar (no crear ni responder).
 *   - Prestador: solo puede ver y responder los requerimientos de SUS autorizaciones.
 * ============================================================
 */

using SSI.API.DTOs.AutorizacionRequerimientos;
using SSI.API.Interfaces;
using SSI.API.Models;

namespace SSI.API.Services
{
    public class AutorizacionRequerimientoService
        : IAutorizacionRequerimientoService
    {
        // Repositorio que encapsula el acceso a la base de datos
        // para requerimientos, autorizaciones, usuarios y CIE-10.
        private readonly
            IAutorizacionRequerimientoRepository
            _repository;

        public AutorizacionRequerimientoService(
            IAutorizacionRequerimientoRepository
                repository)
        {
            _repository = repository;
        }

        /*
         * ObtenerPorAutorizacionAsync: lista todos los requerimientos de una autorización.
         *
         * Paso a paso:
         *   1. Verifica que la autorización exista.
         *   2. Valida que el usuario tenga permiso para ver esa autorización.
         *   3. Obtiene todos los requerimientos de esa autorización desde la BD.
         *   4. Los mapea al DTO de respuesta (modelo de vista para el cliente).
         *
         * Devuelve una tupla: (List<Dto> o null, string Error o null).
         * Si hay error, la lista es null y Error contiene el mensaje.
         */
        public async Task<(
            List<AutorizacionRequerimientoDto>?
                Requerimientos,
            string? Error)>
            ObtenerPorAutorizacionAsync(
                int idAutorizacion,
                string idUsuario,
                string rol)
        {
            // Busca la autorización para verificar que exista y para el control de acceso.
            var autorizacion =
                await _repository
                    .ObtenerAutorizacionAsync(
                        idAutorizacion);

            if (autorizacion is null)
            {
                return (
                    null,
                    "No se encontró la autorización.");
            }

            // Verifica si el usuario tiene permiso para ver los requerimientos de esta autorización.
            // ValidarAccesoConsultaAsync devuelve null si tiene acceso, o un mensaje de error si no.
            var validacionAcceso =
                await ValidarAccesoConsultaAsync(
                    autorizacion,
                    idUsuario,
                    rol);

            if (validacionAcceso is not null)
            {
                return (
                    null,
                    validacionAcceso);
            }

            // Obtiene todos los requerimientos vinculados a esa autorización y los mapea a DTOs.
            var requerimientos =
                await _repository
                    .ObtenerPorAutorizacionAsync(
                        idAutorizacion);

            return (
                requerimientos
                    .Select(MapearDto)
                    .ToList(),
                null);
        }

        /*
         * ObtenerPorIdAsync: obtiene un requerimiento específico por su ID.
         * También aplica el control de acceso: el Prestador solo puede ver
         * requerimientos de sus propias autorizaciones.
         */
        public async Task<(
            AutorizacionRequerimientoDto?
                Requerimiento,
            string? Error)>
            ObtenerPorIdAsync(
                int id,
                string idUsuario,
                string rol)
        {
            // Busca el requerimiento por su clave primaria.
            var requerimiento =
                await _repository
                    .ObtenerPorIdAsync(id);

            if (requerimiento is null)
            {
                return (
                    null,
                    "No se encontró el requerimiento.");
            }

            // Usa la autorización asociada al requerimiento para validar el acceso.
            var validacionAcceso =
                await ValidarAccesoConsultaAsync(
                    requerimiento.Autorizacion,
                    idUsuario,
                    rol);

            if (validacionAcceso is not null)
            {
                return (
                    null,
                    validacionAcceso);
            }

            return (
                MapearDto(requerimiento),
                null);
        }

        /*
         * CrearAsync: el Auditor solicita una ampliación de historia clínica.
         *
         * Reglas de negocio:
         *   - Solo se puede crear sobre una autorización en estado "En revisión".
         *   - Al crear el requerimiento, la autorización pasa a "Pendiente de ampliación".
         *   - Ambas operaciones (crear requerimiento + actualizar autorización)
         *     se hacen en una sola transacción atómica en el repositorio.
         *
         * El idUsuario del Auditor queda registrado como "UsuarioRequirente".
         */
        public async Task<(
            AutorizacionRequerimientoDto?
                Requerimiento,
            string? Error)>
            CrearAsync(
                AutorizacionRequerimientoCreateDto dto,
                string idUsuario)
        {
            // Verifica que la autorización sobre la cual se pide ampliación exista.
            var autorizacion =
                await _repository
                    .ObtenerAutorizacionAsync(
                        dto.IdAutorizacion);

            if (autorizacion is null)
            {
                return (
                    null,
                    "No se encontró la autorización.");
            }

            // Solo se puede pedir ampliación si la autorización está siendo revisada.
            // No tiene sentido pedir más datos si ya fue aprobada, rechazada, etc.
            if (autorizacion.Estado !=
                "En revisión")
            {
                return (
                    null,
                    "Solo se puede solicitar una ampliación sobre una autorización en revisión.");
            }

            // Construye el objeto requerimiento con los datos del DTO y la fecha actual.
            // Los campos de respuesta (RespuestaClinica, IdCie10, etc.) quedan en null
            // porque aún no fue respondido por el Prestador.
            var requerimiento =
                new AutorizacionRequerimiento
                {
                    IdAutorizacion =
                        dto.IdAutorizacion,

                    DetalleRequerimiento =
                        dto
                            .DetalleRequerimiento
                            .Trim(),

                    // Fecha en que el Auditor realizó el requerimiento.
                    FechaRequerimiento =
                        DateTime.Now,

                    // ID del Auditor que solicitó la ampliación.
                    IdUsuarioRequirente =
                        idUsuario,

                    // Campos de respuesta vacíos: el Prestador los completará luego.
                    RespuestaClinica =
                        null,

                    IdCie10 =
                        null,

                    FechaRespuesta =
                        null,

                    IdUsuarioRespondedor =
                        null,

                    // Estado inicial del requerimiento: "Pendiente" de respuesta del Prestador.
                    Estado =
                        "Pendiente"
                };

            // Cambia el estado de la autorización para indicar que está esperando
            // que el Prestador aporte más información clínica.
            autorizacion.Estado =
                "Pendiente de ampliación";

            // Registra quién realizó la última acción sobre la autorización.
            autorizacion.IdUsuarioUltimaAccion =
                idUsuario;

            // Persiste el nuevo requerimiento y la actualización de la autorización
            // en una sola operación atómica (transacción en el repositorio).
            await _repository
                .CrearRequerimientoYActualizarAutorizacionAsync(
                    requerimiento,
                    autorizacion);

            // Vuelve a cargar el requerimiento desde la BD para incluir las
            // propiedades de navegación (usuario, autorización, CIE-10) en el DTO de respuesta.
            var completo =
                await _repository
                    .ObtenerPorIdAsync(
                        requerimiento
                            .IdAutorizacionRequerimiento);

            return (
                completo is null
                    ? null
                    : MapearDto(completo),
                null);
        }

        /*
         * ResponderAsync: el Prestador responde un requerimiento de ampliación.
         *
         * Reglas de negocio:
         *   - Solo se pueden responder requerimientos en estado "Pendiente".
         *   - Solo puede responder el Prestador que está vinculado a esa autorización.
         *   - La respuesta debe incluir información clínica y un código CIE-10 válido y activo.
         *   - Al responder, el requerimiento pasa a "Respondido" y la autorización
         *     vuelve a "En revisión" para que el Auditor continúe su evaluación.
         *
         * Este método implementa una verificación de identidad del Prestador en dos pasos:
         *   1. El usuario tiene el IdPrestador asignado (está vinculado a un prestador).
         *   2. Ese IdPrestador coincide con el de la autorización (es SU autorización).
         */
        public async Task<(
            AutorizacionRequerimientoDto?
                Requerimiento,
            string? Error)>
            ResponderAsync(
                int id,
                AutorizacionRequerimientoRespuestaDto dto,
                string idUsuario)
        {
            // Busca el requerimiento que se quiere responder.
            var requerimiento =
                await _repository
                    .ObtenerPorIdAsync(id);

            if (requerimiento is null)
            {
                return (
                    null,
                    "No se encontró el requerimiento.");
            }

            // Solo se pueden responder requerimientos que estén esperando respuesta.
            // Un requerimiento ya "Respondido" no se puede modificar.
            if (requerimiento.Estado !=
                "Pendiente")
            {
                return (
                    null,
                    "El requerimiento ya fue respondido.");
            }

            // Carga los datos del usuario Prestador para verificar su identidad.
            var usuario =
                await _repository
                    .ObtenerUsuarioAsync(
                        idUsuario);

            if (usuario is null)
            {
                return (
                    null,
                    "No se encontró el usuario autenticado.");
                }

            // El usuario Prestador debe tener un IdPrestador asignado en su perfil.
            // Si no tiene, no está correctamente vinculado a un prestador y no puede responder.
            if (!usuario.IdPrestador.HasValue)
            {
                return (
                    null,
                    "El usuario Prestador no se encuentra vinculado con un prestador.");
            }

            // Verifica que el Prestador que responde sea el MISMO que está en la autorización.
            // Un Prestador no puede responder requerimientos de autorizaciones de otro Prestador.
            if (requerimiento
                    .Autorizacion
                    .IdPrestador !=
                usuario.IdPrestador.Value)
            {
                return (
                    null,
                    "El prestador no tiene permiso para responder este requerimiento.");
            }

            // Valida que el código CIE-10 enviado exista y esté activo en la BD.
            // CIE-10 es la Clasificación Internacional de Enfermedades (diagnósticos médicos).
            var cie10 =
                await _repository
                    .ObtenerCie10ActivoAsync(
                        dto.IdCie10);

            if (cie10 is null)
            {
                return (
                    null,
                    "No se encontró el diagnóstico CIE10 o se encuentra inactivo.");
            }

            // ── Actualiza el requerimiento con la respuesta del Prestador ─────

            // Texto de la respuesta clínica (historia clínica, justificación médica, etc.).
            requerimiento.RespuestaClinica =
                dto.RespuestaClinica.Trim();

            // Código diagnóstico CIE-10 que el Prestador asigna a la respuesta.
            requerimiento.IdCie10 =
                dto.IdCie10;

            // Fecha y hora en que se realizó la respuesta.
            requerimiento.FechaRespuesta =
                DateTime.Now;

            // ID del Prestador que respondió el requerimiento.
            requerimiento.IdUsuarioRespondedor =
                idUsuario;

            // El requerimiento ahora está "Respondido"; no se puede volver a responder.
            requerimiento.Estado =
                "Respondido";

            // ── Actualiza la autorización para retomar la revisión ────────────

            // El diagnóstico CIE-10 aportado por el Prestador también se vincula
            // a la autorización para que el Auditor lo tenga disponible.
            requerimiento
                .Autorizacion
                .IdCie10 =
                dto.IdCie10;

            // La autorización vuelve a "En revisión" para que el Auditor pueda
            // continuar evaluándola con la nueva información clínica aportada.
            requerimiento
                .Autorizacion
                .Estado =
                "En revisión";

            // Registra al Prestador como el último en actuar sobre la autorización.
            requerimiento
                .Autorizacion
                .IdUsuarioUltimaAccion =
                idUsuario;

            // Persiste el requerimiento respondido y la autorización actualizada
            // en una sola operación atómica.
            await _repository
                .ResponderRequerimientoYActualizarAutorizacionAsync(
                    requerimiento,
                    requerimiento.Autorizacion);

            // Recarga el requerimiento desde la BD para devolver el DTO completo
            // con todas las propiedades de navegación populadas.
            var completo =
                await _repository
                    .ObtenerPorIdAsync(id);

            return (
                completo is null
                    ? null
                    : MapearDto(completo),
                null);
        }

        /*
         * ValidarAccesoConsultaAsync: determina si el usuario puede ver un requerimiento.
         *
         * Reglas:
         *   - Auditor y Empleado: acceso total, pueden ver todos los requerimientos.
         *   - Prestador: solo puede ver requerimientos de SUS propias autorizaciones.
         *   - Cualquier otro rol: acceso denegado.
         *
         * Devuelve null si tiene acceso, o un mensaje de error string si no.
         */
        private async Task<string?>
            ValidarAccesoConsultaAsync(
                Autorizacion autorizacion,
                string idUsuario,
                string rol)
        {
            // Auditor y Empleado pueden consultar cualquier requerimiento sin restricción.
            if (rol == "Empleado" ||
                rol == "Auditor")
            {
                return null;
            }

            // Cualquier rol distinto de Prestador (ej. Afiliado) no tiene acceso a requerimientos.
            if (rol != "Prestador")
            {
                return
                    "El rol no tiene permiso para consultar requerimientos.";
            }

            // Si es Prestador, carga sus datos para verificar a qué prestador está vinculado.
            var usuario =
                await _repository
                    .ObtenerUsuarioAsync(
                        idUsuario);

            if (usuario is null)
            {
                return
                    "No se encontró el usuario autenticado.";
            }

            // El usuario Prestador debe tener un IdPrestador asignado en su perfil.
            if (!usuario.IdPrestador.HasValue)
            {
                return
                    "El usuario Prestador no se encuentra vinculado con un prestador.";
            }

            // El Prestador solo puede ver requerimientos de autorizaciones que le pertenecen.
            // Se compara el IdPrestador del usuario con el IdPrestador de la autorización.
            if (usuario.IdPrestador.Value !=
                autorizacion.IdPrestador)
            {
                return
                    "El prestador no tiene permiso para consultar este requerimiento.";
            }

            // Si llegó hasta aquí, el Prestador tiene acceso a este requerimiento.
            return null;
        }

        /*
         * MapearDto: convierte un modelo de base de datos (AutorizacionRequerimiento)
         * al DTO de respuesta (AutorizacionRequerimientoDto) que se envía al cliente.
         *
         * Esto implementa el patrón DTO (Data Transfer Object): separa el modelo
         * interno de la BD del objeto que se expone en la API, permitiendo
         * controlar exactamente qué datos llegan al cliente.
         */
        private static
            AutorizacionRequerimientoDto
            MapearDto(
                AutorizacionRequerimiento
                    requerimiento)
        {
            return new
                AutorizacionRequerimientoDto
            {
                // ID de este requerimiento específico.
                IdAutorizacionRequerimiento =
                    requerimiento
                        .IdAutorizacionRequerimiento,

                // ID de la autorización a la que pertenece el requerimiento.
                IdAutorizacion =
                    requerimiento
                        .IdAutorizacion,

                // Número de autorización legible para el usuario (no el ID interno).
                NumeroAutorizacion =
                    requerimiento
                        .Autorizacion
                        .NumeroAutorizacion,

                // Texto del requerimiento escrito por el Auditor.
                DetalleRequerimiento =
                    requerimiento
                        .DetalleRequerimiento,

                // Fecha en que el Auditor hizo el requerimiento.
                FechaRequerimiento =
                    requerimiento
                        .FechaRequerimiento,

                // ID del usuario (Auditor) que realizó el requerimiento.
                IdUsuarioRequirente =
                    requerimiento
                        .IdUsuarioRequirente,

                // Nombre formateado ("Apellido, Nombre") del Auditor requirente.
                NombreUsuarioRequirente =
                    ObtenerNombreUsuario(
                        requerimiento
                            .UsuarioRequirente),

                // Texto de la respuesta clínica aportada por el Prestador (null si no fue respondido).
                RespuestaClinica =
                    requerimiento
                        .RespuestaClinica,

                // ID del diagnóstico CIE-10 vinculado a la respuesta (null si no fue respondido).
                IdCie10 =
                    requerimiento
                        .IdCie10,

                // Código alfanumérico del diagnóstico CIE-10 (ej. "J18.9" para neumonía).
                CodigoCie10 =
                    requerimiento
                        .Cie10
                        ?.Codigo,

                // Descripción textual del diagnóstico CIE-10.
                DescripcionCie10 =
                    requerimiento
                        .Cie10
                        ?.Descripcion,

                // Fecha en que el Prestador respondió (null si no fue respondido).
                FechaRespuesta =
                    requerimiento
                        .FechaRespuesta,

                // ID del usuario (Prestador) que respondió (null si no fue respondido).
                IdUsuarioRespondedor =
                    requerimiento
                        .IdUsuarioRespondedor,

                // Nombre formateado del Prestador respondedor (null si no fue respondido).
                // El operador ternario evita llamar ObtenerNombreUsuario con null.
                NombreUsuarioRespondedor =
                    requerimiento
                        .UsuarioRespondedor
                        is null
                            ? null
                            : ObtenerNombreUsuario(
                                requerimiento
                                    .UsuarioRespondedor),

                // Estado actual del requerimiento: "Pendiente" o "Respondido".
                Estado =
                    requerimiento.Estado
            };
        }

        /*
         * ObtenerNombreUsuario: formatea el nombre de un usuario como "Apellido, Nombre".
         * Se usa para mostrar el nombre del Auditor y del Prestador en el DTO de respuesta.
         */
        private static string
            ObtenerNombreUsuario(
                ApplicationUser usuario)
        {
            return
                $"{usuario.Apellido}, " +
                $"{usuario.Nombre}";
        }
    }
}
