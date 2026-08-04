// ============================================================
// Cie10Controller - Catálogo de diagnósticos CIE-10
// ============================================================
// CIE-10 (Clasificación Internacional de Enfermedades, 10.ª revisión)
// es el estándar internacional de la OMS para codificar diagnósticos
// médicos (ej.: J18.9 = Neumonía no especificada).
//
// En SSI, cada solicitud de autorización médica incluye el código
// CIE-10 del diagnóstico del paciente. Este catálogo es la fuente
// de verdad de los códigos y descripciones válidos en el sistema.
//
// El catálogo CIE-10 típicamente se carga masivamente al inicio
// del proyecto (seed de base de datos) y raramente se modifica.
// Sin embargo, se proveen endpoints de escritura para permitir
// actualizaciones cuando aparecen revisiones del estándar.
//
// Acceso:
//   - Lectura (GET):           cualquier usuario autenticado
//     (Prestadores y Empleados buscan diagnósticos al cargar solicitudes)
//   - Alta/Modificación/Baja:  solo Administrador o Empleado
//
// BAJA LÓGICA:
//   El DELETE marca el código como inactivo. Un código inactivo
//   no puede usarse en nuevas solicitudes, pero las autorizaciones
//   históricas que lo tenían quedan conservadas.
// ============================================================

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SSI.API.DTOs.Cie10;
using SSI.API.DTOs.Common;
using SSI.API.Interfaces;

namespace SSI.API.Controllers
{
    // [Authorize] base en la clase: cualquier autenticado puede consultar.
    // La ruta es "api/cie10" (el nombre de la clase sin "Controller").
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class Cie10Controller : ControllerBase
    {
        // Servicio con la lógica del catálogo CIE-10.
        private readonly ICie10Service _service;

        // Inyección de dependencia por constructor.
        public Cie10Controller(
            ICie10Service service)
        {
            _service = service;
        }

        // --------------------------------------------------------
        // GET api/cie10?pagina=1&tamanioPagina=10&buscar=...&incluirInactivos=false
        // --------------------------------------------------------
        // Lista diagnósticos CIE-10 con paginación y búsqueda.
        // El parámetro buscar permite filtrar por código (ej.: "J18")
        // o por descripción (ej.: "neumonía").
        // Muy usado por el frontend al armar solicitudes de autorización:
        // el usuario escribe el diagnóstico y se autocompletada con este endpoint.
        [HttpGet]
        public async Task<
            ActionResult<PagedResponseDto<Cie10Dto>>>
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
        // GET api/cie10/{id}
        // --------------------------------------------------------
        // Obtiene un código CIE-10 puntual por su ID interno.
        // Nota: el ID interno (int) es distinto del código alfanumérico
        // del estándar (ej.: "J18.9"). El frontend usará el ID interno
        // al vincular el diagnóstico a una autorización.
        [HttpGet("{id:int}")]
        public async Task<ActionResult<Cie10Dto>>
            ObtenerPorId(int id)
        {
            // null del servicio indica que no se encontró el código.
            var cie10 =
                await _service.ObtenerPorIdAsync(id);

            if (cie10 is null)
            {
                return NotFound(new
                {
                    mensaje =
                        "No se encontró el CIE10."
                });
            }

            return Ok(cie10);
        }

        // --------------------------------------------------------
        // POST api/cie10
        // --------------------------------------------------------
        // Agrega un nuevo código CIE-10 al catálogo.
        // Si el código alfanumérico ya existe → 409 Conflict.
        // Éxito → 201 Created con Location: api/cie10/{id}.
        [Authorize(Roles = "Administrador,Empleado")]
        [HttpPost]
        public async Task<ActionResult<Cie10Dto>>
            Crear([FromBody] Cie10CreateDto dto)
        {
            var resultado =
                await _service.CrearAsync(dto);

            // Código alfanumérico duplicado u otros errores de negocio → 409.
            if (resultado.Error is not null)
            {
                return Conflict(new
                {
                    mensaje = resultado.Error
                });
            }

            // 201 Created: devuelve el código CIE-10 con su ID asignado.
            return CreatedAtAction(
                nameof(ObtenerPorId),
                new
                {
                    id = resultado.Cie10!.IdCie10
                },
                resultado.Cie10);
        }

        // --------------------------------------------------------
        // PUT api/cie10/{id}
        // --------------------------------------------------------
        // Actualiza la descripción u otros datos de un código CIE-10.
        // Útil cuando la OMS publica revisiones del estándar y cambian
        // las descripciones de ciertos códigos.
        // Respuestas: 200 OK, 404 Not Found, 409 Conflict.
        [Authorize(Roles = "Administrador,Empleado")]
        [HttpPut("{id:int}")]
        public async Task<ActionResult<Cie10Dto>>
            Actualizar(
                int id,
                [FromBody] Cie10UpdateDto dto)
        {
            var resultado =
                await _service.ActualizarAsync(
                    id,
                    dto);

            if (resultado.Error is not null)
            {
                // El servicio usa "No se encontró" para indicar que el
                // código CIE-10 con ese id no existe en el catálogo.
                if (resultado.Error.Contains(
                    "No se encontró"))
                {
                    return NotFound(new
                    {
                        mensaje = resultado.Error
                    });
                }

                // Otros errores de negocio (código alfanumérico duplicado, etc.)
                return Conflict(new
                {
                    mensaje = resultado.Error
                });
            }

            return Ok(resultado.Cie10);
        }

        // --------------------------------------------------------
        // DELETE api/cie10/{id}  → BAJA LÓGICA
        // --------------------------------------------------------
        // Marca el código CIE-10 como inactivo sin eliminarlo.
        // Un código inactivo no puede usarse en nuevas solicitudes
        // de autorización, pero los registros históricos se preservan.
        [Authorize(Roles = "Administrador,Empleado")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult>
            Eliminar(int id)
        {
            // resultado.Exito es false si el código no existe o
            // si ya estaba inactivo (el servicio define la regla).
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
                    "El CIE10 fue dado de baja correctamente."
            });
        }
    }
}
