// ============================================================
// AutorizacionesController - Ciclo de vida de autorizaciones
// ============================================================
// Este es el controller PRINCIPAL del sistema SSI.
// Gestiona todo el flujo de una autorización médica:
//   Prestador/Empleado solicitan → Auditor revisa →
//   Auditor autoriza, rechaza o pide ampliación →
//   Prestador/Empleado pueden anular mientras está en revisión.
//
// [Authorize] a nivel de clase garantiza que NINGÚN endpoint
// sea accesible sin un JWT válido. Cada método además restringe
// los roles permitidos, aplicando el principio de mínimo privilegio.
//
// Patrón de respuestas HTTP usadas en este controller:
//   200 OK          → operación exitosa, devuelve el recurso
//   201 Created     → recurso creado, incluye Location header
//   400 BadRequest  → datos del body inválidos
//   401 Unauthorized→ token ausente o claims incompletos
//   403 Forbidden   → token válido pero sin permiso para el recurso
//   404 Not Found   → recurso solicitado no existe
//   409 Conflict    → regla de negocio violada (estado incorrecto, etc.)
// ============================================================

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using SSI.API.DTOs.Autorizaciones;
using SSI.API.DTOs.Common;
using SSI.API.Interfaces;

namespace SSI.API.Controllers
{
    // [Authorize] base: todo método requiere token válido.
    // Cada endpoint puede agregar restricción de roles adicional.
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class AutorizacionesController
        : ControllerBase
    {
        // Servicio que contiene toda la lógica de negocio.
        // El controller solo traduce entre HTTP y el servicio.
        private readonly
            IAutorizacionService
            _service;

        // Inyección de dependencia del servicio de autorizaciones.
        public AutorizacionesController(
            IAutorizacionService service)
        {
            _service = service;
        }

        // --------------------------------------------------------
        // GET api/autorizaciones?pagina=1&tamanioPagina=10&buscar=...&estado=...
        // --------------------------------------------------------
        // Listar autorizaciones con paginación y filtros opcionales.
        // Todos los roles pueden acceder, pero el SERVICE aplica
        // filtros automáticos según el rol:
        //   - Afiliado: solo ve sus propias autorizaciones
        //   - Prestador: solo las vinculadas a su institución
        //   - Empleado/Auditor: pueden ver todas
        // El controller extrae el contexto del usuario del JWT y
        // lo pasa al servicio para que realice el filtrado correcto.
        [Authorize(
            Roles =
                "Afiliado,Prestador,Empleado,Auditor")]
        [HttpGet]
        public async Task<
            ActionResult<
                PagedResponseDto<
                    AutorizacionResumenDto>>>
            ObtenerPaginado(
                [FromQuery] int pagina = 1,
                [FromQuery]
                    int tamanioPagina = 10,
                [FromQuery]
                    string? buscar = null,
                [FromQuery]
                    string? estado = null)
        {
            // Extraemos IdUsuario y Rol del token JWT mediante el helper privado.
            // Si el token no contiene los claims esperados, devolvemos 401.
            var contexto =
                ObtenerContextoUsuario();

            if (contexto.Error is not null)
            {
                return Unauthorized(new
                {
                    mensaje =
                        contexto.Error
                });
            }

            // El servicio recibe el rol para saber qué filtros aplicar.
            // PagedResponseDto incluye los ítems y metadatos de paginación
            // (página actual, total de páginas, total de registros).
            var resultado =
                await _service
                    .ObtenerPaginadoAsync(
                        pagina,
                        tamanioPagina,
                        buscar,
                        estado,
                        contexto.IdUsuario!,
                        contexto.Rol!);

            if (resultado.Error is not null)
            {
                return Conflict(new
                {
                    mensaje =
                        resultado.Error
                });
            }

            return Ok(
                resultado.Resultado);
        }

        // --------------------------------------------------------
        // GET api/autorizaciones/{id}
        // --------------------------------------------------------
        // Obtiene el detalle completo de una autorización.
        // El servicio valida que el usuario tenga permiso para
        // ver ESA autorización específica (un Afiliado no puede ver
        // la autorización de otro afiliado, por ejemplo).
        // Respuestas posibles: 200, 401, 403, 404, 409.
        [Authorize(
            Roles =
                "Afiliado,Prestador,Empleado,Auditor")]
        [HttpGet("{id:int}")]
        public async Task<
            ActionResult<AutorizacionDto>>
            ObtenerPorId(int id)
        {
            var contexto =
                ObtenerContextoUsuario();

            if (contexto.Error is not null)
            {
                return Unauthorized(new
                {
                    mensaje =
                        contexto.Error
                });
            }

            var resultado =
                await _service
                    .ObtenerPorIdAsync(
                        id,
                        contexto.IdUsuario!,
                        contexto.Rol!);

            if (resultado.Error is not null)
            {
                // El servicio usa mensajes descriptivos para indicar el tipo
                // de error. El controller inspecciona el texto para elegir
                // el código HTTP correcto (patrón simple pero efectivo).
                if (resultado.Error.Contains(
                    "No se encontró"))
                {
                    return NotFound(new
                    {
                        mensaje =
                            resultado.Error
                    });
                }

                // "permiso" en el mensaje indica que el recurso existe
                // pero el usuario no tiene derecho a verlo → 403 Forbid.
                if (resultado.Error.Contains(
                    "permiso"))
                {
                    return Forbid();
                }

                // Cualquier otro error de negocio → 409 Conflict.
                return Conflict(new
                {
                    mensaje =
                        resultado.Error
                });
            }

            return Ok(
                resultado.Autorizacion);
        }

        // --------------------------------------------------------
        // POST api/autorizaciones/solicitar
        // --------------------------------------------------------
        // Crea una nueva solicitud de autorización médica.
        // Solo Prestador y Empleado pueden iniciar el proceso.
        //   - Prestador: crea solicitudes para sus propios pacientes.
        //   - Empleado: puede crear en nombre de cualquier afiliado.
        // En caso de éxito devuelve 201 Created con el Location
        // header apuntando al GET del nuevo recurso (ObtenerPorId).
        // Si la solicitud genera múltiples autorizaciones (ej.: varios
        // períodos), el Location apunta a la primera.
        [Authorize(
            Roles =
                "Prestador,Empleado")]
        [HttpPost("solicitar")]
        public async Task<
            ActionResult<
                AutorizacionSolicitudResultadoDto>>
            CrearSolicitud(
                [FromBody]
                    AutorizacionSolicitudCreateDto
                    dto)
        {
            var contexto =
                ObtenerContextoUsuario();

            if (contexto.Error is not null)
            {
                return Unauthorized(new
                {
                    mensaje =
                        contexto.Error
                });
            }

            var resultado =
                await _service
                    .CrearSolicitudAsync(
                        dto,
                        contexto.IdUsuario!,
                        contexto.Rol!);

            if (resultado.Error is not null)
            {
                if (resultado.Error.Contains(
                    "No se encontró"))
                {
                    return NotFound(new
                    {
                        mensaje =
                            resultado.Error
                    });
                }

                // "solamente puede" cubre casos como un Prestador que
                // intenta crear una solicitud para un afiliado de otra
                // institución → 403 Forbidden.
                if (resultado.Error.Contains(
                        "permiso") ||
                    resultado.Error.Contains(
                        "solamente puede"))
                {
                    return Forbid();
                }

                return Conflict(new
                {
                    mensaje =
                        resultado.Error
                });
            }

            // 201 Created: el recurso fue creado exitosamente.
            // CreatedAtAction genera el header "Location: api/autorizaciones/{id}"
            // apuntando al primer id de las autorizaciones creadas.
            return CreatedAtAction(
                nameof(ObtenerPorId),
                new
                {
                    id =
                        resultado
                            .Resultado!
                            .Autorizaciones
                            .First()
                            .IdAutorizacion
                },
                resultado.Resultado);
        }

        // --------------------------------------------------------
        // PUT api/autorizaciones/{id}/autorizar
        // --------------------------------------------------------
        // Solo el Auditor puede aprobar una autorización.
        // La autorización debe estar en estado "En revisión";
        // si está en otro estado, el servicio devuelve error de negocio.
        // Usa ProcesarResultadoAuditor() para evitar duplicar
        // la lógica de manejo de errores en los tres endpoints del Auditor.
        [Authorize(Roles = "Auditor")]
        [HttpPut("{id:int}/autorizar")]
        public async Task<
            ActionResult<AutorizacionDto>>
            Autorizar(
                int id,
                [FromBody]
                    AutorizacionAutorizarDto dto)
        {
            // Para los endpoints del Auditor solo necesitamos el IdUsuario,
            // no el rol (ya está garantizado por [Authorize(Roles="Auditor")]).
            var idUsuario =
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(
                idUsuario))
            {
                return Unauthorized();
            }

            var resultado =
                await _service
                    .AutorizarAsync(
                        id,
                        dto,
                        idUsuario);

            // Delegamos el mapeo de error→HTTP al método helper compartido.
            return ProcesarResultadoAuditor(
                resultado.Autorizacion,
                resultado.Error);
        }

        // --------------------------------------------------------
        // PUT api/autorizaciones/{id}/rechazar
        // --------------------------------------------------------
        // Solo el Auditor puede rechazar una autorización.
        // Similar a Autorizar, pero cambia el estado a "Rechazada".
        // Se requiere que el DTO incluya el motivo del rechazo.
        [Authorize(Roles = "Auditor")]
        [HttpPut("{id:int}/rechazar")]
        public async Task<
            ActionResult<AutorizacionDto>>
            Rechazar(
                int id,
                [FromBody]
                    AutorizacionRechazarDto dto)
        {
            var idUsuario =
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(
                idUsuario))
            {
                return Unauthorized();
            }

            var resultado =
                await _service
                    .RechazarAsync(
                        id,
                        dto,
                        idUsuario);

            return ProcesarResultadoAuditor(
                resultado.Autorizacion,
                resultado.Error);
        }

        // --------------------------------------------------------
        // PUT api/autorizaciones/{id}/cambiar-plan
        // --------------------------------------------------------
        // Solo el Auditor puede cambiar el plan de cobertura.
        // Esta operación recalcula automáticamente los coseguros
        // asociados a la autorización según el nuevo plan.
        // La autorización debe estar en estado "En revisión".
        [Authorize(Roles = "Auditor")]
        [HttpPut("{id:int}/cambiar-plan")]
        public async Task<
            ActionResult<AutorizacionDto>>
            CambiarPlan(
                int id,
                [FromBody]
                    AutorizacionCambiarPlanDto dto)
        {
            var idUsuario =
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(
                idUsuario))
            {
                return Unauthorized();
            }

            var resultado =
                await _service
                    .CambiarPlanAsync(
                        id,
                        dto,
                        idUsuario);

            return ProcesarResultadoAuditor(
                resultado.Autorizacion,
                resultado.Error);
        }

        // --------------------------------------------------------
        // PUT api/autorizaciones/{id}/anular
        // --------------------------------------------------------
        // Prestador o Empleado pueden anular una autorización,
        // pero solo mientras esté en estado "En revisión".
        // Una autorización ya aprobada o rechazada no puede anularse.
        // Se necesita el contexto completo (IdUsuario + Rol) para
        // que el servicio verifique que el solicitante sea el dueño
        // de la autorización (un Prestador no puede anular la de otro).
        [Authorize(
            Roles =
                "Prestador,Empleado")]
        [HttpPut("{id:int}/anular")]
        public async Task<
            ActionResult<AutorizacionDto>>
            Anular(
                int id,
                [FromBody]
                    AutorizacionAnularDto dto)
        {
            var contexto =
                ObtenerContextoUsuario();

            if (contexto.Error is not null)
            {
                return Unauthorized(new
                {
                    mensaje =
                        contexto.Error
                });
            }

            var resultado =
                await _service
                    .AnularAsync(
                        id,
                        dto,
                        contexto.IdUsuario!,
                        contexto.Rol!);

            if (resultado.Error is not null)
            {
                if (resultado.Error.Contains(
                    "No se encontró"))
                {
                    return NotFound(new
                    {
                        mensaje =
                            resultado.Error
                    });
                }

                if (resultado.Error.Contains(
                    "permiso"))
                {
                    return Forbid();
                }

                return Conflict(new
                {
                    mensaje =
                        resultado.Error
                });
            }

            return Ok(
                resultado.Autorizacion);
        }

        // --------------------------------------------------------
        // Helper privado: ProcesarResultadoAuditor
        // --------------------------------------------------------
        // Los tres endpoints del Auditor (autorizar, rechazar,
        // cambiar-plan) comparten exactamente la misma lógica de
        // traducción de errores a códigos HTTP. En lugar de
        // duplicar los if/return en cada método, se extrae en este
        // helper privado que recibe el objeto y el string de error
        // y devuelve el ActionResult correcto.
        // Retorna ActionResult<T> en lugar de IActionResult para
        // mantener el tipo fuerte en Swagger/OpenAPI.
        private ActionResult<AutorizacionDto>
            ProcesarResultadoAuditor(
                AutorizacionDto? autorizacion,
                string? error)
        {
            if (error is not null)
            {
                // El servicio no encontró la autorización con ese id.
                if (error.Contains(
                    "No se encontró"))
                {
                    return NotFound(new
                    {
                        mensaje = error
                    });
                }

                // Cualquier otra violación de regla de negocio (ej.:
                // intentar autorizar algo que no está "En revisión").
                return Conflict(new
                {
                    mensaje = error
                });
            }

            // Todo salió bien: devolvemos la autorización actualizada.
            return Ok(autorizacion);
        }

        // --------------------------------------------------------
        // Helper privado: ObtenerContextoUsuario
        // --------------------------------------------------------
        // Extrae del JWT los dos datos que el servicio necesita
        // para tomar decisiones de acceso y filtrado:
        //   - IdUsuario: el GUID del usuario autenticado (claim "sub").
        //   - Rol: el primer rol del usuario en orden de precedencia.
        //
        // Se devuelve una tupla con tres campos posibles:
        //   (IdUsuario, Rol, null)   → todo OK
        //   (null, null, "mensaje")  → error, el controller responde 401
        //
        // La prioridad de roles es: Auditor > Empleado > Prestador > Afiliado.
        // Esto importa si un usuario tuviera múltiples roles (caso raro).
        private (
            string? IdUsuario,
            string? Rol,
            string? Error)
            ObtenerContextoUsuario()
        {
            // ClaimTypes.NameIdentifier es el claim estándar para el ID
            // del usuario. ASP.NET Core lo extrae automáticamente del JWT
            // al validar el token en el middleware de autenticación.
            var idUsuario =
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(
                idUsuario))
            {
                return (
                    null,
                    null,
                    "No se pudo identificar al usuario autenticado.");
            }

            // Determinamos el rol efectivo mediante expresión ternaria encadenada.
            // User.IsInRole() consulta los claims de tipo ClaimTypes.Role del token.
            var rol =
                User.IsInRole("Auditor")
                    ? "Auditor"
                    : User.IsInRole("Empleado")
                        ? "Empleado"
                        : User.IsInRole(
                            "Prestador")
                            ? "Prestador"
                            : User.IsInRole(
                                "Afiliado")
                                ? "Afiliado"
                                : null;

            // Si el token no tiene ninguno de los roles esperados,
            // algo está mal en la configuración → devolvemos error.
            if (rol is null)
            {
                return (
                    null,
                    null,
                    "No se pudo determinar el rol del usuario.");
            }

            // Tupla de éxito: IdUsuario y Rol disponibles, sin error.
            return (
                idUsuario,
                rol,
                null);
        }
    }
}
