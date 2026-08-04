// ============================================================
// AfiliadosController - CRUD de afiliados
// ============================================================
// Gestiona el alta, consulta, modificación y baja de afiliados.
// Un afiliado es la persona que posee cobertura médica en el sistema.
//
// Roles y permisos:
//   - Lectura (GET):     cualquier usuario autenticado ([Authorize] base)
//   - Escritura (POST/PUT/DELETE): solo Administrador o Empleado
//
// BAJA LÓGICA vs. ELIMINACIÓN FÍSICA:
//   El endpoint DELETE NO borra el registro de la base de datos.
//   Realiza una "baja lógica": marca al afiliado como inactivo
//   (flag Activo = false). Esto permite mantener el historial de
//   autorizaciones pasadas vinculadas al afiliado, ya que eliminar
//   físicamente el registro rompería integridad referencial.
//   Para ver inactivos se puede usar el parámetro incluirInactivos=true en GET.
// ============================================================

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SSI.API.DTOs.Afiliados;
using SSI.API.DTOs.Common;
using SSI.API.Interfaces;

namespace SSI.API.Controllers
{
    // [Authorize] sin roles en la clase: cualquier usuario autenticado
    // puede acceder a los endpoints de lectura (GET).
    // Los endpoints de escritura agregan su propia restricción de roles.
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class AfiliadosController : ControllerBase
    {
        // Servicio que encapsula la lógica de negocio de afiliados.
        private readonly IAfiliadoService _service;

        // Inyección de dependencia del servicio de afiliados.
        public AfiliadosController(
            IAfiliadoService service)
        {
            _service = service;
        }

        // --------------------------------------------------------
        // GET api/afiliados?pagina=1&tamanioPagina=10&buscar=...&incluirInactivos=false
        // --------------------------------------------------------
        // Lista afiliados con soporte de paginación y búsqueda.
        // Por defecto solo muestra afiliados activos.
        // Con incluirInactivos=true también aparecen los dados de baja.
        // No hay restricción de rol adicional: todos los autenticados ven la lista.
        [HttpGet]
        public async Task<
            ActionResult<PagedResponseDto<AfiliadoDto>>>
            ObtenerPaginado(
                [FromQuery] int pagina = 1,
                [FromQuery] int tamanioPagina = 10,
                [FromQuery] string? buscar = null,
                [FromQuery] bool incluirInactivos = false)
        {
            // El servicio aplica la paginación y el filtro de texto
            // y devuelve directamente el PagedResponseDto sin errores.
            var resultado =
                await _service.ObtenerPaginadoAsync(
                    pagina,
                    tamanioPagina,
                    buscar,
                    incluirInactivos);

            // Este endpoint no tiene casos de error definidos:
            // una lista vacía es un resultado válido (200 OK con Items=[]).
            return Ok(resultado);
        }

        // --------------------------------------------------------
        // GET api/afiliados/{id}
        // --------------------------------------------------------
        // Obtiene un afiliado puntual por su ID entero.
        // Si no existe devuelve 404 Not Found con un mensaje descriptivo.
        [HttpGet("{id:int}")]
        public async Task<ActionResult<AfiliadoDto>>
            ObtenerPorId(int id)
        {
            // El servicio devuelve null si no encuentra el afiliado,
            // en lugar de lanzar una excepción (patrón de retorno null).
            var afiliado =
                await _service.ObtenerPorIdAsync(id);

            if (afiliado is null)
            {
                return NotFound(new
                {
                    mensaje =
                        "No se encontró el afiliado."
                });
            }

            return Ok(afiliado);
        }

        // --------------------------------------------------------
        // POST api/afiliados
        // --------------------------------------------------------
        // Crea un nuevo afiliado en el sistema.
        // Solo Administrador y Empleado pueden registrar afiliados.
        // Si el DNI u otro campo único ya existe, el servicio devuelve
        // un error de negocio y se responde 409 Conflict.
        // En caso de éxito devuelve 201 Created con el afiliado creado
        // y el Location header apuntando al GET del nuevo recurso.
        [Authorize(Roles = "Administrador,Empleado")]
        [HttpPost]
        public async Task<ActionResult<AfiliadoDto>>
            Crear([FromBody] AfiliadoCreateDto dto)
        {
            var resultado =
                await _service.CrearAsync(dto);

            // El servicio puede rechazar la creación si hay violaciones
            // de unicidad (DNI duplicado, número de afiliado repetido, etc.).
            if (resultado.Error is not null)
            {
                return Conflict(new
                {
                    mensaje = resultado.Error
                });
            }

            // 201 Created: se devuelve el afiliado creado y el header
            // Location con la URL del nuevo recurso (api/afiliados/{id}).
            return CreatedAtAction(
                nameof(ObtenerPorId),
                new
                {
                    id = resultado.Afiliado!.IdAfiliado
                },
                resultado.Afiliado);
        }

        // --------------------------------------------------------
        // PUT api/afiliados/{id}
        // --------------------------------------------------------
        // Actualiza los datos de un afiliado existente.
        // Solo Administrador y Empleado tienen permiso.
        // Respuestas posibles: 200 OK, 404 Not Found, 409 Conflict.
        [Authorize(Roles = "Administrador,Empleado")]
        [HttpPut("{id:int}")]
        public async Task<ActionResult<AfiliadoDto>>
            Actualizar(
                int id,
                [FromBody] AfiliadoUpdateDto dto)
        {
            var resultado =
                await _service.ActualizarAsync(id, dto);

            if (resultado.Error is not null)
            {
                // El afiliado no existe → 404.
                if (resultado.Error.Contains(
                    "No se encontró"))
                {
                    return NotFound(new
                    {
                        mensaje = resultado.Error
                    });
                }

                // Cualquier otra violación de negocio → 409 Conflict.
                return Conflict(new
                {
                    mensaje = resultado.Error
                });
            }

            // 200 OK con los datos actualizados del afiliado.
            return Ok(resultado.Afiliado);
        }

        // --------------------------------------------------------
        // DELETE api/afiliados/{id}
        // --------------------------------------------------------
        // BAJA LÓGICA: NO elimina el registro físicamente.
        // Marca al afiliado como inactivo (Activo = false) para
        // preservar la integridad referencial con autorizaciones históricas.
        // Un afiliado dado de baja no puede solicitar nuevas autorizaciones,
        // pero sus registros históricos quedan accesibles.
        // Devuelve 200 OK con mensaje (no 204 No Content) para que el
        // cliente pueda mostrar la confirmación al usuario.
        [Authorize(Roles = "Administrador,Empleado")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Eliminar(int id)
        {
            // resultado.Exito es un booleano que indica si la operación
            // de baja lógica se completó correctamente.
            var resultado =
                await _service.EliminarAsync(id);

            if (!resultado.Exito)
            {
                // El afiliado no existe → 404.
                if (resultado.Error?.Contains(
                    "No se encontró") == true)
                {
                    return NotFound(new
                    {
                        mensaje = resultado.Error
                    });
                }

                // Por ejemplo, si el afiliado ya estaba inactivo → 409.
                return Conflict(new
                {
                    mensaje = resultado.Error
                });
            }

            // 200 OK: la baja lógica se realizó correctamente.
            // Se confirma con un mensaje legible por el usuario.
            return Ok(new
            {
                mensaje =
                    "El afiliado fue dado de baja correctamente."
            });
        }
    }
}
