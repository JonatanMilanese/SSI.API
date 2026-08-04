// ============================================================
// PlanesController - Catálogo de planes de cobertura médica
// ============================================================
// Un "plan" define el nivel de cobertura que tiene un afiliado
// (ej.: Plan Básico, Plan Familiar, Plan Premium).
// El plan determina los porcentajes de coseguro (la parte que
// paga el afiliado) aplicados a cada prestación autorizada.
//
// Este controller es relevante en el flujo de autorizaciones:
// cuando un Auditor cambia el plan de una autorización
// (PUT /{id}/cambiar-plan en AutorizacionesController),
// el sistema recalcula los coseguros usando los datos de este catálogo.
//
// Acceso:
//   - Lectura (GET):           cualquier usuario autenticado
//   - Alta/Modificación/Baja:  solo Administrador o Empleado
//
// BAJA LÓGICA:
//   El DELETE marca el plan como inactivo para preservar el historial.
//   Los afiliados con ese plan en autorizaciones pasadas siguen con
//   sus registros intactos.
// ============================================================

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SSI.API.DTOs.Common;
using SSI.API.DTOs.Planes;
using SSI.API.Interfaces;

namespace SSI.API.Controllers
{
    // [Authorize] base en la clase: lectura abierta a autenticados,
    // escritura restringida a roles con privilegio de administración.
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class PlanesController : ControllerBase
    {
        // Servicio con la lógica del catálogo de planes.
        private readonly IPlanService _service;

        // Inyección de dependencia por constructor.
        public PlanesController(IPlanService service)
        {
            _service = service;
        }

        // --------------------------------------------------------
        // GET api/planes?pagina=1&tamanioPagina=10&buscar=...&incluirInactivos=false
        // --------------------------------------------------------
        // Lista planes con paginación y búsqueda.
        // Los planes activos son los que pueden asignarse a afiliados
        // y autorizaciones. Los inactivos solo se ven con incluirInactivos=true.
        [HttpGet]
        public async Task<
            ActionResult<PagedResponseDto<PlanDto>>>
            ObtenerPaginado(
                [FromQuery] int pagina = 1,
                [FromQuery] int tamanioPagina = 10,
                [FromQuery] string? buscar = null,
                [FromQuery] bool incluirInactivos = false)
        {
            var resultado =
                await _service.ObtenerPaginadoAsync(
                    pagina,
                    tamanioPagina,
                    buscar,
                    incluirInactivos);

            // Lista vacía es válida → 200 OK.
            return Ok(resultado);
        }

        // --------------------------------------------------------
        // GET api/planes/{id}
        // --------------------------------------------------------
        // Obtiene un plan puntual por ID.
        // Devuelve 404 si el plan no existe en el catálogo.
        [HttpGet("{id:int}")]
        public async Task<ActionResult<PlanDto>>
            ObtenerPorId(int id)
        {
            // El servicio devuelve null si no encuentra el plan.
            var plan = await _service.ObtenerPorIdAsync(id);

            if (plan is null)
            {
                return NotFound(new
                {
                    mensaje = "No se encontró el plan."
                });
            }

            return Ok(plan);
        }

        // --------------------------------------------------------
        // POST api/planes
        // --------------------------------------------------------
        // Crea un nuevo plan en el catálogo.
        // El plan incluye datos como nombre, descripción y los
        // porcentajes de coseguro por tipo de prestación.
        // Si el nombre del plan ya existe → 409 Conflict.
        // Éxito → 201 Created con Location: api/planes/{id}.
        [Authorize(Roles = "Administrador,Empleado")]
        [HttpPost]
        public async Task<ActionResult<PlanDto>>
            Crear([FromBody] PlanCreateDto dto)
        {
            var resultado =
                await _service.CrearAsync(dto);

            // El servicio reporta errores de negocio (nombre duplicado, etc.)
            if (resultado.Error is not null)
            {
                return Conflict(new
                {
                    mensaje = resultado.Error
                });
            }

            // 201 Created: devuelve el plan creado con su ID asignado.
            return CreatedAtAction(
                nameof(ObtenerPorId),
                new
                {
                    id = resultado.Plan!.IdPlan
                },
                resultado.Plan);
        }

        // --------------------------------------------------------
        // PUT api/planes/{id}
        // --------------------------------------------------------
        // Actualiza los datos y/o coseguros de un plan existente.
        // Cambiar los coseguros de un plan activo afecta los cálculos
        // de futuras autorizaciones; las pasadas quedan con los valores
        // que tenían al momento de la autorización.
        // Respuestas: 200 OK, 404 Not Found, 409 Conflict.
        [Authorize(Roles = "Administrador,Empleado")]
        [HttpPut("{id:int}")]
        public async Task<ActionResult<PlanDto>>
            Actualizar(
                int id,
                [FromBody] PlanUpdateDto dto)
        {
            var resultado =
                await _service.ActualizarAsync(id, dto);

            if (resultado.Error is not null)
            {
                // El servicio usa "No se encontró" para indicar 404.
                if (resultado.Error.Contains(
                    "No se encontró"))
                {
                    return NotFound(new
                    {
                        mensaje = resultado.Error
                    });
                }

                return Conflict(new
                {
                    mensaje = resultado.Error
                });
            }

            return Ok(resultado.Plan);
        }

        // --------------------------------------------------------
        // DELETE api/planes/{id}  → BAJA LÓGICA
        // --------------------------------------------------------
        // Marca el plan como inactivo sin eliminarlo físicamente.
        // Un plan inactivo no puede asignarse a nuevas autorizaciones,
        // pero el historial con ese plan se conserva intacto.
        [Authorize(Roles = "Administrador,Empleado")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Eliminar(int id)
        {
            var resultado =
                await _service.EliminarAsync(id);

            if (!resultado.Exito)
            {
                if (resultado.Error?.Contains(
                    "No se encontró") == true)
                {
                    return NotFound(new
                    {
                        mensaje = resultado.Error
                    });
                }

                return Conflict(new
                {
                    mensaje = resultado.Error
                });
            }

            // 200 OK con confirmación de baja lógica.
            return Ok(new
            {
                mensaje =
                    "El plan fue dado de baja correctamente."
            });
        }
    }
}
