// ============================================================
// PrestadoresController - Catálogo de prestadores médicos
// ============================================================
// Un "prestador" es la entidad médica (clínica, sanatorio,
// médico particular) que brinda los servicios cubiertos por SSI.
// Este controller gestiona el catálogo maestro de prestadores.
//
// Acceso:
//   - Lectura (GET):           cualquier usuario autenticado
//   - Alta/Modificación/Baja:  solo Administrador o Empleado
//
// BAJA LÓGICA:
//   El DELETE no elimina el prestador de la base de datos.
//   Lo marca como inactivo para conservar el historial de
//   autorizaciones asociadas a ese prestador.
//   El parámetro incluirInactivos=true en GET permite verlos.
// ============================================================

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SSI.API.DTOs.Common;
using SSI.API.DTOs.Prestadores;
using SSI.API.Interfaces;

namespace SSI.API.Controllers
{
    // [Authorize] base: cualquier autenticado puede leer.
    // Los endpoints de escritura agregan restricción de rol.
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class PrestadoresController : ControllerBase
    {
        // Servicio con la lógica del catálogo de prestadores.
        private readonly IPrestadorService _service;

        // Inyección de dependencia por constructor.
        public PrestadoresController(
            IPrestadorService service)
        {
            _service = service;
        }

        // --------------------------------------------------------
        // GET api/prestadores?pagina=1&tamanioPagina=10&buscar=...&incluirInactivos=false
        // --------------------------------------------------------
        // Lista prestadores con paginación y búsqueda.
        // Útil al crear solicitudes de autorización: el Empleado
        // necesita buscar y seleccionar el prestador.
        [HttpGet]
        public async Task<
            ActionResult<PagedResponseDto<PrestadorDto>>>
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

            // Lista vacía es un resultado válido → 200 OK.
            return Ok(resultado);
        }

        // --------------------------------------------------------
        // GET api/prestadores/{id}
        // --------------------------------------------------------
        // Obtiene un prestador puntual por ID.
        // Devuelve 404 si no existe en el catálogo.
        [HttpGet("{id:int}")]
        public async Task<ActionResult<PrestadorDto>>
            ObtenerPorId(int id)
        {
            // El servicio devuelve null si no encuentra el prestador.
            var prestador =
                await _service.ObtenerPorIdAsync(id);

            if (prestador is null)
            {
                return NotFound(new
                {
                    mensaje =
                        "No se encontró el prestador."
                });
            }

            return Ok(prestador);
        }

        // --------------------------------------------------------
        // POST api/prestadores
        // --------------------------------------------------------
        // Registra un nuevo prestador en el catálogo.
        // Si el CUIT u otro campo único está duplicado → 409.
        // Éxito → 201 Created con Location: api/prestadores/{id}.
        [Authorize(Roles = "Administrador,Empleado")]
        [HttpPost]
        public async Task<ActionResult<PrestadorDto>>
            Crear([FromBody] PrestadorCreateDto dto)
        {
            var resultado =
                await _service.CrearAsync(dto);

            // El servicio informa errores de negocio (CUIT duplicado,
            // datos incompletos, etc.) mediante el campo Error.
            if (resultado.Error is not null)
            {
                return Conflict(new
                {
                    mensaje = resultado.Error
                });
            }

            // 201 Created con el prestador creado y su ID asignado.
            return CreatedAtAction(
                nameof(ObtenerPorId),
                new
                {
                    id = resultado.Prestador!.IdPrestador
                },
                resultado.Prestador);
        }

        // --------------------------------------------------------
        // PUT api/prestadores/{id}
        // --------------------------------------------------------
        // Actualiza los datos de un prestador existente.
        // Respuestas: 200 OK, 404 Not Found, 409 Conflict.
        [Authorize(Roles = "Administrador,Empleado")]
        [HttpPut("{id:int}")]
        public async Task<ActionResult<PrestadorDto>>
            Actualizar(
                int id,
                [FromBody] PrestadorUpdateDto dto)
        {
            var resultado =
                await _service.ActualizarAsync(id, dto);

            if (resultado.Error is not null)
            {
                // El servicio usa el texto "No se encontró" para indicar 404.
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

            return Ok(resultado.Prestador);
        }

        // --------------------------------------------------------
        // DELETE api/prestadores/{id}  → BAJA LÓGICA
        // --------------------------------------------------------
        // Marca el prestador como inactivo sin eliminarlo físicamente.
        // Las autorizaciones históricas siguen referenciando al prestador.
        // Un prestador dado de baja no puede recibir nuevas autorizaciones.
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
                    "El prestador fue dado de baja correctamente."
            });
        }
    }
}
