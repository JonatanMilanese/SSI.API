// ============================================================
// InstitucionesController - Catálogo de instituciones médicas
// ============================================================
// Una "institución" es el establecimiento o entidad médica
// donde se realizan las prestaciones (hospital, clínica, etc.).
// Las instituciones se relacionan con los prestadores: un prestador
// puede estar asociado a una o más instituciones.
//
// Acceso:
//   - Lectura (GET):           cualquier usuario autenticado
//   - Alta/Modificación/Baja:  solo Administrador o Empleado
//
// BAJA LÓGICA:
//   El DELETE marca la institución como inactiva sin eliminarla.
//   Esto preserva la integridad con prestadores e historial
//   de autorizaciones vinculadas a esa institución.
// ============================================================

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SSI.API.DTOs.Common;
using SSI.API.DTOs.Instituciones;
using SSI.API.Interfaces;

namespace SSI.API.Controllers
{
    // [Authorize] base: lectura abierta, escritura restringida por rol.
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class InstitucionesController : ControllerBase
    {
        // Servicio con la lógica del catálogo de instituciones.
        private readonly IInstitucionService _service;

        // Inyección de dependencia por constructor.
        public InstitucionesController(
            IInstitucionService service)
        {
            _service = service;
        }

        // --------------------------------------------------------
        // GET api/instituciones?pagina=1&tamanioPagina=10&buscar=...&incluirInactivas=false
        // --------------------------------------------------------
        // Lista instituciones con paginación y búsqueda por nombre.
        // Los prestadores (rol Prestador) necesitan consultar las
        // instituciones disponibles al gestionar sus datos.
        [HttpGet]
        public async Task<
            ActionResult<PagedResponseDto<InstitucionDto>>>
            ObtenerPaginado(
                [FromQuery] int pagina = 1,
                [FromQuery] int tamanioPagina = 10,
                [FromQuery] string? buscar = null,
                [FromQuery] bool incluirInactivas = false)
        {
            var resultado =
                await _service.ObtenerPaginadoAsync(
                    pagina,
                    tamanioPagina,
                    buscar,
                    incluirInactivas);

            // Lista vacía es válida → 200 OK con Items=[].
            return Ok(resultado);
        }

        // --------------------------------------------------------
        // GET api/instituciones/{id}
        // --------------------------------------------------------
        // Obtiene una institución puntual por ID.
        // Devuelve 404 si no existe en el catálogo.
        [HttpGet("{id:int}")]
        public async Task<ActionResult<InstitucionDto>>
            ObtenerPorId(int id)
        {
            // null del servicio indica que no se encontró el registro.
            var institucion =
                await _service.ObtenerPorIdAsync(id);

            if (institucion is null)
            {
                return NotFound(new
                {
                    mensaje =
                        "No se encontró la institución."
                });
            }

            return Ok(institucion);
        }

        // --------------------------------------------------------
        // POST api/instituciones
        // --------------------------------------------------------
        // Registra una nueva institución en el catálogo.
        // Si el nombre u otro campo único ya existe → 409 Conflict.
        // Éxito → 201 Created con Location: api/instituciones/{id}.
        [Authorize(Roles = "Administrador,Empleado")]
        [HttpPost]
        public async Task<ActionResult<InstitucionDto>>
            Crear([FromBody] InstitucionCreateDto dto)
        {
            var resultado =
                await _service.CrearAsync(dto);

            // El servicio reporta errores de negocio mediante el campo Error.
            if (resultado.Error is not null)
            {
                return Conflict(new
                {
                    mensaje = resultado.Error
                });
            }

            // 201 Created: devuelve la institución con su ID asignado.
            return CreatedAtAction(
                nameof(ObtenerPorId),
                new
                {
                    id = resultado.Institucion!.IdInstitucion
                },
                resultado.Institucion);
        }

        // --------------------------------------------------------
        // PUT api/instituciones/{id}
        // --------------------------------------------------------
        // Actualiza los datos de una institución existente.
        // Respuestas: 200 OK, 404 Not Found, 409 Conflict.
        [Authorize(Roles = "Administrador,Empleado")]
        [HttpPut("{id:int}")]
        public async Task<ActionResult<InstitucionDto>>
            Actualizar(
                int id,
                [FromBody] InstitucionUpdateDto dto)
        {
            var resultado =
                await _service.ActualizarAsync(id, dto);

            if (resultado.Error is not null)
            {
                // El servicio incluye "No se encontró" para indicar 404.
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

            return Ok(resultado.Institucion);
        }

        // --------------------------------------------------------
        // DELETE api/instituciones/{id}  → BAJA LÓGICA
        // --------------------------------------------------------
        // Marca la institución como inactiva en lugar de eliminarla.
        // Los prestadores vinculados y el historial de autorizaciones
        // quedan intactos y consultables.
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
                    "La institución fue dada de baja correctamente."
            });
        }
    }
}
