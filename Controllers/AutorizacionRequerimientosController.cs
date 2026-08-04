// ============================================================
// AutorizacionRequerimientosController
// Flujo de ampliación de historia clínica
// ============================================================
// Cuando el Auditor necesita más información antes de aprobar
// o rechazar una autorización, genera un "requerimiento":
// una solicitud formal de ampliación de historia clínica.
//
// Flujo completo:
//   1. Auditor crea el requerimiento (POST /)
//      → la autorización queda en estado "Requiere información"
//   2. Prestador carga la documentación adicional (PUT /{id}/responder)
//      → la autorización vuelve a "En revisión" para que el Auditor
//        pueda tomar una decisión final.
//
// El Afiliado NO tiene acceso a este controller: los requerimientos
// son una comunicación entre el sistema médico (Prestador) y el
// equipo de auditoría (Auditor/Empleado).
// ============================================================

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using SSI.API.DTOs.AutorizacionRequerimientos;
using SSI.API.Interfaces;

namespace SSI.API.Controllers
{
    // [Authorize] base en la clase: token obligatorio en todos los endpoints.
    // La ruta base será "api/autorizacionrequerimientos".
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class
        AutorizacionRequerimientosController
        : ControllerBase
    {
        // Servicio especializado en la lógica de requerimientos.
        // Separado del IAutorizacionService para respetar el principio
        // de responsabilidad única (SRP).
        private readonly
            IAutorizacionRequerimientoService
            _service;

        // Constructor con inyección de dependencia.
        public AutorizacionRequerimientosController(
            IAutorizacionRequerimientoService
                service)
        {
            _service = service;
        }

        // --------------------------------------------------------
        // GET api/autorizacionrequerimientos/autorizacion/{idAutorizacion}
        // --------------------------------------------------------
        // Lista todos los requerimientos de una autorización específica.
        // Prestador, Empleado y Auditor pueden consultar; el servicio
        // verifica que el usuario tenga acceso a esa autorización.
        // Devuelve una lista (no paginada) de requerimientos.
        [Authorize(
            Roles =
                "Prestador,Empleado,Auditor")]
        [HttpGet(
            "autorizacion/{idAutorizacion:int}")]
        public async Task<
            ActionResult<
                List<
                    AutorizacionRequerimientoDto>>>
            ObtenerPorAutorizacion(
                int idAutorizacion)
        {
            // Extraemos el contexto del usuario (IdUsuario + Rol)
            // del JWT para que el servicio pueda filtrar por permisos.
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
                    .ObtenerPorAutorizacionAsync(
                        idAutorizacion,
                        contexto.IdUsuario!,
                        contexto.Rol!);

            if (resultado.Error is not null)
            {
                // La autorización asociada no existe.
                if (resultado.Error.Contains(
                    "No se encontró"))
                {
                    return NotFound(new
                    {
                        mensaje =
                            resultado.Error
                    });
                }

                // El usuario no tiene permiso para ver esa autorización.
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

            // 200 OK con la lista de requerimientos de esa autorización.
            return Ok(
                resultado.Requerimientos);
        }

        // --------------------------------------------------------
        // GET api/autorizacionrequerimientos/{id}
        // --------------------------------------------------------
        // Obtiene un requerimiento puntual por su ID.
        // El servicio valida que el usuario tenga acceso al
        // requerimiento (verificando la autorización relacionada).
        [Authorize(
            Roles =
                "Prestador,Empleado,Auditor")]
        [HttpGet("{id:int}")]
        public async Task<
            ActionResult<
                AutorizacionRequerimientoDto>>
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
                resultado.Requerimiento);
        }

        // --------------------------------------------------------
        // POST api/autorizacionrequerimientos
        // --------------------------------------------------------
        // Solo el Auditor puede crear un requerimiento.
        // El body (AutorizacionRequerimientoCreateDto) incluye el
        // id de la autorización y el detalle de qué información
        // adicional se necesita.
        // Al crear el requerimiento, el servicio cambia el estado
        // de la autorización a "Requiere información", bloqueando
        // nuevas acciones del Auditor hasta que el Prestador responda.
        // Nota: devuelve 200 OK (no 201 Created) porque el DTO de
        // resultado no tiene un ID propio para armar el Location header.
        [Authorize(Roles = "Auditor")]
        [HttpPost]
        public async Task<
            ActionResult<
                AutorizacionRequerimientoDto>>
            Crear(
                [FromBody]
                    AutorizacionRequerimientoCreateDto
                    dto)
        {
            // Para este endpoint solo necesitamos el IdUsuario
            // (el rol ya está garantizado por [Authorize(Roles="Auditor")]).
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
                    .CrearAsync(
                        dto,
                        idUsuario);

            if (resultado.Error is not null)
            {
                // La autorización referenciada no existe o no está en
                // un estado que permita crear requerimientos.
                if (resultado.Error.Contains(
                    "No se encontró"))
                {
                    return NotFound(new
                    {
                        mensaje =
                            resultado.Error
                    });
                }

                return Conflict(new
                {
                    mensaje =
                        resultado.Error
                });
            }

            // 200 OK con el requerimiento creado.
            return Ok(
                resultado.Requerimiento);
        }

        // --------------------------------------------------------
        // PUT api/autorizacionrequerimientos/{id}/responder
        // --------------------------------------------------------
        // Solo el Prestador puede responder un requerimiento.
        // El body incluye la documentación o información adicional
        // que el Auditor solicitó.
        // Efecto secundario importante: al responder, el servicio
        // cambia automáticamente el estado de la autorización
        // de "Requiere información" a "En revisión", habilitando
        // al Auditor para tomar una decisión final.
        [Authorize(Roles = "Prestador")]
        [HttpPut("{id:int}/responder")]
        public async Task<
            ActionResult<
                AutorizacionRequerimientoDto>>
            Responder(
                int id,
                [FromBody]
                    AutorizacionRequerimientoRespuestaDto
                    dto)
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
                    .ResponderAsync(
                        id,
                        dto,
                        idUsuario);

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

                // Un Prestador solo puede responder requerimientos de
                // autorizaciones propias → 403 si intenta responder ajenas.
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

            // 200 OK con el requerimiento actualizado (ya marcado como respondido).
            return Ok(
                resultado.Requerimiento);
        }

        // --------------------------------------------------------
        // Helper privado: ObtenerContextoUsuario
        // --------------------------------------------------------
        // Mismo patrón que en AutorizacionesController:
        // extrae IdUsuario y Rol del JWT y los devuelve como tupla.
        // La diferencia con el controller principal es que aquí
        // no existe el rol "Afiliado" (ese rol no puede operar
        // sobre requerimientos de historia clínica).
        private (
            string? IdUsuario,
            string? Rol,
            string? Error)
            ObtenerContextoUsuario()
        {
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

            // Prioridad: Auditor > Empleado > Prestador.
            // El Afiliado no está en esta lista porque no tiene
            // acceso a ningún endpoint de este controller.
            var rol =
                User.IsInRole("Auditor")
                    ? "Auditor"
                    : User.IsInRole("Empleado")
                        ? "Empleado"
                        : User.IsInRole(
                            "Prestador")
                            ? "Prestador"
                            : null;

            if (rol is null)
            {
                return (
                    null,
                    null,
                    "No se pudo determinar el rol del usuario.");
            }

            return (
                idUsuario,
                rol,
                null);
        }
    }
}
