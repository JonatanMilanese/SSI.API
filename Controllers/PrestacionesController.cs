// ============================================================
// PrestacionesController - Catálogo de prestaciones médicas
// ============================================================
// Una "prestación" es un procedimiento o servicio médico cubierto
// por el sistema (ej.: consulta clínica, radiografía, cirugía).
// Este controller gestiona el catálogo maestro de prestaciones.
//
// Acceso:
//   - Lectura (GET):           cualquier usuario autenticado
//   - Alta/Modificación/Baja:  solo Administrador o Empleado
//
// BAJA LÓGICA:
//   El DELETE no elimina la prestación de la base de datos.
//   La marca como inactiva para preservar el historial de
//   autorizaciones que ya referencian esa prestación.
//   El parámetro incluirInactivas=true en GET permite verlas.
// ============================================================

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SSI.API.DTOs.Common;
using SSI.API.DTOs.Prestaciones;
using SSI.API.Interfaces;

namespace SSI.API.Controllers
{
    // [Authorize] base en la clase: cualquier autenticado puede leer.
    // Los endpoints de escritura añaden restricción de rol.
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class PrestacionesController : ControllerBase
    {
        // Servicio que encapsula la lógica del catálogo de prestaciones.
        private readonly IPrestacionService _service;

        // Inyección de dependencia por constructor.
        public PrestacionesController(
            IPrestacionService service)
        {
            _service = service;
        }

        // --------------------------------------------------------
        // GET api/prestaciones?pagina=1&tamanioPagina=10&buscar=...&incluirInactivas=false
        // --------------------------------------------------------
        // Lista prestaciones con paginación y búsqueda por nombre o código.
        // Accesible a todos los roles autenticados (para armar solicitudes
        // de autorización el Prestador necesita buscar prestaciones).
        [HttpGet]
        public async Task<
            ActionResult<PagedResponseDto<PrestacionDto>>>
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

            // El listado no tiene casos de error: lista vacía es 200 OK.
            return Ok(resultado);
        }

        // --------------------------------------------------------
        // GET api/prestaciones/{id}
        // --------------------------------------------------------
        // Obtiene una prestación puntual por su ID entero.
        // Devuelve 404 si no existe (activa o inactiva).
        [HttpGet("{id:int}")]
        public async Task<ActionResult<PrestacionDto>>
            ObtenerPorId(int id)
        {
            var prestacion =
                await _service.ObtenerPorIdAsync(id);

            // null del servicio indica que no se encontró el registro.
            if (prestacion is null)
            {
                return NotFound(new
                {
                    mensaje =
                        "No se encontró la prestación."
                });
            }

            return Ok(prestacion);
        }

        // --------------------------------------------------------
        // POST api/prestaciones
        // --------------------------------------------------------
        // Agrega una nueva prestación al catálogo.
        // Solo Administrador y Empleado pueden dar de alta prestaciones.
        // Si el código de prestación ya existe → 409 Conflict.
        // Éxito → 201 Created con Location: api/prestaciones/{id}.
        [Authorize(Roles = "Administrador,Empleado")]
        [HttpPost]
        public async Task<ActionResult<PrestacionDto>>
            Crear([FromBody] PrestacionCreateDto dto)
        {
            var resultado =
                await _service.CrearAsync(dto);

            // El servicio reporta errores de unicidad u otras validaciones
            // de negocio mediante el campo Error del resultado.
            if (resultado.Error is not null)
            {
                return Conflict(new
                {
                    mensaje = resultado.Error
                });
            }

            // 201 Created: devuelve la prestación creada con su ID asignado.
            return CreatedAtAction(
                nameof(ObtenerPorId),
                new
                {
                    id = resultado.Prestacion!.IdPrestacion
                },
                resultado.Prestacion);
        }

        // --------------------------------------------------------
        // PUT api/prestaciones/{id}
        // --------------------------------------------------------
        // Actualiza los datos de una prestación existente.
        // Respuestas: 200 OK, 404 Not Found, 409 Conflict.
        [Authorize(Roles = "Administrador,Empleado")]
        [HttpPut("{id:int}")]
        public async Task<ActionResult<PrestacionDto>>
            Actualizar(
                int id,
                [FromBody] PrestacionUpdateDto dto)
        {
            var resultado =
                await _service.ActualizarAsync(id, dto);

            if (resultado.Error is not null)
            {
                // El servicio indica "No se encontró" cuando el id no existe.
                if (resultado.Error.Contains(
                    "No se encontró"))
                {
                    return NotFound(new
                    {
                        mensaje = resultado.Error
                    });
                }

                // Otros errores de negocio (código duplicado, etc.) → 409.
                return Conflict(new
                {
                    mensaje = resultado.Error
                });
            }

            return Ok(resultado.Prestacion);
        }

        // --------------------------------------------------------
        // DELETE api/prestaciones/{id}  → BAJA LÓGICA
        // --------------------------------------------------------
        // Marca la prestación como inactiva en lugar de eliminarla.
        // Esto preserva la integridad con autorizaciones históricas
        // que ya referencian esta prestación.
        // Devuelve 200 OK con mensaje de confirmación.
        [Authorize(Roles = "Administrador,Empleado")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Eliminar(int id)
        {
            // resultado.Exito indica si la baja lógica pudo realizarse.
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

                // Por ejemplo, ya estaba inactiva → 409 Conflict.
                return Conflict(new
                {
                    mensaje = resultado.Error
                });
            }

            // 200 OK con mensaje legible para el usuario final.
            return Ok(new
            {
                mensaje =
                    "La prestación fue dada de baja correctamente."
            });
        }
    }
}
