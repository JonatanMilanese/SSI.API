// ============================================================
// CONTROLLER: PrestadoresInstitucionesController
// ============================================================
// Propósito: Gestiona la relación N:N (muchos a muchos) entre
// Prestadores e Instituciones dentro del sistema SSI.
//
// ¿Qué es un PrestadorInstitucion?
//   Es el registro que indica "el prestador X trabaja / atiende
//   en la institución Y". Un prestador puede estar asociado a
//   múltiples instituciones (ej: un médico que atiende en varios
//   sanatorios) y una institución puede tener múltiples
//   prestadores.
//
// ¿Por qué existe esta tabla?
//   Permite que el sistema sepa en qué lugares físicos el
//   prestador está habilitado para brindar atención. Esto puede
//   ser necesario al registrar o auditar autorizaciones
//   (saber en qué institución se realizará la prestación).
//
// Ruta base: api/prestadoresinstituciones
// [Route("api/[controller]")] → [controller] = "prestadoresinstituciones"
//
// Seguridad: [Authorize] en la clase → todos los endpoints exigen
// JWT válido. Los endpoints de escritura (POST/PUT/DELETE) además
// restringen a roles Administrador y Empleado.
// ============================================================

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SSI.API.DTOs.Common;
using SSI.API.DTOs.PrestadoresInstituciones;
using SSI.API.Interfaces;

namespace SSI.API.Controllers
{
    // [ApiController]: habilita validación automática de modelos, binding
    // automático de parámetros y respuestas de error estandarizadas.
    [ApiController]
    // Ruta base del controller. Todos los endpoints heredan este prefijo.
    [Route("api/[controller]")]
    // Requiere autenticación JWT para todos los endpoints del controller.
    // Un request sin header Authorization: Bearer <token> recibe 401.
    [Authorize]
    public class PrestadoresInstitucionesController
        : ControllerBase
    {
        // Referencia a la interfaz del servicio de lógica de negocio.
        // Se inyecta por DI. El controller solo orquesta; la lógica
        // de validación y acceso a datos vive en el servicio.
        private readonly
            IPrestadorInstitucionService
            _service;

        // Constructor con inyección de dependencia.
        // ASP.NET resuelve IPrestadorInstitucionService desde el contenedor
        // de DI configurado en Program.cs.
        public PrestadoresInstitucionesController(
            IPrestadorInstitucionService service)
        {
            _service = service;
        }

        // ------------------------------------------------------------
        // ENDPOINT 1: Listado paginado de PrestadorInstituciones
        // ------------------------------------------------------------
        // Método HTTP : GET
        // Ruta        : GET api/prestadoresinstituciones
        // Acceso      : Cualquier usuario autenticado (Afiliado, Prestador,
        //               Empleado, Administrador, Auditor).
        // Respuestas  : 200 OK con PagedResponseDto<PrestadorInstitucionDto>
        //
        // Query string aceptado:
        //   ?pagina=1            → página actual (default 1)
        //   ?tamanioPagina=10    → registros por página (default 10)
        //   ?buscar=sanatorio    → filtro de texto libre sobre nombre del
        //                          prestador o de la institución
        //   ?incluirInactivos=false → si true trae relaciones dadas de baja
        //
        // La respuesta paginada evita traer todos los registros de la BD
        // de una sola vez; el cliente navega página a página.
        //
        // Ejemplo: GET api/prestadoresinstituciones?pagina=1&buscar=clinica
        [HttpGet]
        public async Task<
            ActionResult<
                PagedResponseDto<
                    PrestadorInstitucionDto>>>
            ObtenerPaginado(
                [FromQuery] int pagina = 1,
                [FromQuery]
                    int tamanioPagina = 10,
                [FromQuery]
                    string? buscar = null,
                [FromQuery]
                    bool incluirInactivos =
                        false)
        {
            // Delega la consulta paginada al servicio.
            // El servicio filtra, ordena y mapea las entidades a DTOs.
            var resultado =
                await _service
                    .ObtenerPaginadoAsync(
                        pagina,
                        tamanioPagina,
                        buscar,
                        incluirInactivos);

            // 200 OK siempre, incluso si la lista de Items está vacía.
            return Ok(resultado);
        }

        // ------------------------------------------------------------
        // ENDPOINT 2: Obtener un PrestadorInstitucion por ID
        // ------------------------------------------------------------
        // Método HTTP : GET
        // Ruta        : GET api/prestadoresinstituciones/{id}
        // Acceso      : Cualquier usuario autenticado.
        // Respuestas  : 200 OK con PrestadorInstitucionDto
        //               404 NotFound si no existe el registro
        //
        // {id:int} es una restricción de tipo en la ruta. ASP.NET solo
        // enruta al método si el segmento es un entero válido.
        //
        // Ejemplo: GET api/prestadoresinstituciones/15
        [HttpGet("{id:int}")]
        public async Task<
            ActionResult<
                PrestadorInstitucionDto>>
            ObtenerPorId(int id)
        {
            // Busca en la BD el registro con ese id.
            var relacion =
                await _service
                    .ObtenerPorIdAsync(id);

            // Si el servicio retorna null, el registro no existe.
            // Se retorna 404 con un mensaje JSON descriptivo.
            if (relacion is null)
            {
                return NotFound(new
                {
                    mensaje =
                        "No se encontró la relación entre el prestador y la institución."
                });
            }

            // 200 OK: retorna el DTO con los datos de la relación.
            return Ok(relacion);
        }

        // ------------------------------------------------------------
        // ENDPOINT 3: Crear una nueva relación PrestadorInstitucion
        // ------------------------------------------------------------
        // Método HTTP : POST
        // Ruta        : POST api/prestadoresinstituciones
        // Acceso      : Solo Administrador o Empleado.
        //               Un Prestador no puede auto-asociarse a una institución;
        //               esa decisión es exclusivamente administrativa.
        // Respuestas  : 201 Created con PrestadorInstitucionDto
        //               404 NotFound si el prestador o la institución no existen
        //               409 Conflict si la relación ya existe (duplicado)
        //
        // Body esperado (JSON, PrestadorInstitucionCreateDto):
        //   {
        //     "idPrestador": 10,
        //     "idInstitucion": 3
        //   }
        //   Pueden incluirse otros campos según el DTO (ej: FechaDesde).
        //
        // Por qué solo Administrador/Empleado:
        //   La habilitación de un prestador en una institución es un acto
        //   administrativo de la obra social. Los prestadores solo pueden
        //   operar; los afiliados solo consultan.
        [Authorize(
            Roles =
                "Administrador,Empleado")]
        [HttpPost]
        public async Task<
            ActionResult<
                PrestadorInstitucionDto>>
            Crear(
                [FromBody]
                PrestadorInstitucionCreateDto dto)
        {
            // El servicio intenta insertar la relación y retorna
            // un resultado con PrestadorInstitucion (si éxito) o Error (string).
            var resultado =
                await _service.CrearAsync(dto);

            // Patrón de manejo de errores: se inspecciona el texto del error
            // para determinar el código HTTP de respuesta apropiado.
            if (resultado.Error is not null)
            {
                // "No se encontró" → el idPrestador o idInstitucion no existen.
                // Se retorna 404 NotFound.
                if (resultado.Error.Contains(
                    "No se encontró"))
                {
                    return NotFound(new
                    {
                        mensaje =
                            resultado.Error
                    });
                }

                // Otro error (ej: "la relación ya existe") → 409 Conflict.
                return Conflict(new
                {
                    mensaje =
                        resultado.Error
                });
            }

            // 201 Created: se generó el registro exitosamente.
            // CreatedAtAction construye el header Location apuntando a
            // GET api/prestadoresinstituciones/{nuevoId}
            // El body contiene el DTO del registro recién creado.
            return CreatedAtAction(
                nameof(ObtenerPorId),
                new
                {
                    id = resultado
                        .PrestadorInstitucion!
                        .IdPrestadorInstitucion
                },
                resultado
                    .PrestadorInstitucion);
        }

        // ------------------------------------------------------------
        // ENDPOINT 4: Actualizar una relación PrestadorInstitucion
        // ------------------------------------------------------------
        // Método HTTP : PUT
        // Ruta        : PUT api/prestadoresinstituciones/{id}
        // Acceso      : Solo Administrador o Empleado.
        // Respuestas  : 200 OK con PrestadorInstitucionDto actualizado
        //               404 NotFound si el id no existe
        //               409 Conflict si la actualización genera inconsistencia
        //
        // Body esperado (JSON, PrestadorInstitucionUpdateDto):
        //   {
        //     "idPrestador": 10,       ← se puede cambiar a qué prestador apunta
        //     "idInstitucion": 5       ← se puede cambiar la institución
        //   }
        //
        // Caso de uso típico: corregir un error de carga (idInstitucion equivocado).
        // O actualizar información adicional de la relación (ej: FechaHasta).
        [Authorize(
            Roles =
                "Administrador,Empleado")]
        [HttpPut("{id:int}")]
        public async Task<
            ActionResult<
                PrestadorInstitucionDto>>
            Actualizar(
                int id,
                [FromBody]
                PrestadorInstitucionUpdateDto dto)
        {
            // id viene de la URL (ruta), dto viene del body JSON.
            var resultado =
                await _service
                    .ActualizarAsync(id, dto);

            // Inspección del error para elegir el código HTTP.
            if (resultado.Error is not null)
            {
                // El registro a actualizar no existe → 404.
                if (resultado.Error.Contains(
                    "No se encontró"))
                {
                    return NotFound(new
                    {
                        mensaje =
                            resultado.Error
                    });
                }

                // Otro error de lógica → 409 Conflict.
                return Conflict(new
                {
                    mensaje =
                        resultado.Error
                });
            }

            // 200 OK: devuelve el DTO con los datos actualizados.
            return Ok(
                resultado
                    .PrestadorInstitucion);
        }

        // ------------------------------------------------------------
        // ENDPOINT 5: Dar de baja una relación PrestadorInstitucion
        // ------------------------------------------------------------
        // Método HTTP : DELETE
        // Ruta        : DELETE api/prestadoresinstituciones/{id}
        // Acceso      : Solo Administrador o Empleado.
        // Respuestas  : 200 OK con mensaje de confirmación
        //               404 NotFound si el id no existe
        //               409 Conflict si hay restricción que impide la baja
        //
        // Al dar de baja, el prestador deja de figurar como activo en
        // esa institución. Si más adelante el prestador vuelve a atender
        // allí, se crea un nuevo registro (o se reactiva el existente,
        // según la lógica del servicio).
        //
        // IActionResult se usa (en vez de ActionResult<T>) porque en éxito
        // retorna { mensaje: string } y en error retorna { mensaje: string }
        // ambos distintos semánticamente aunque tienen la misma estructura.
        [Authorize(
            Roles =
                "Administrador,Empleado")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult>
            Eliminar(int id)
        {
            // El servicio retorna un objeto con Exito (bool) y Error (string?).
            var resultado =
                await _service
                    .EliminarAsync(id);

            // Si Exito es false, el servicio encontró un impedimento.
            if (!resultado.Exito)
            {
                // resultado.Error?.Contains() → operador ?. para evitar
                // NullReferenceException si Error es null.
                // == true porque ?. puede retornar bool? (nullable bool).
                if (resultado.Error?.Contains(
                    "No se encontró") == true)
                {
                    // El registro no existe → 404 NotFound.
                    return NotFound(new
                    {
                        mensaje =
                            resultado.Error
                    });
                }

                // Otro error (ej: no se puede dar de baja por dependencias) → 409.
                return Conflict(new
                {
                    mensaje =
                        resultado.Error
                });
            }

            // 200 OK: la relación fue dada de baja correctamente.
            // El mensaje se incluye en el body para informar al frontend.
            return Ok(new
            {
                mensaje =
                    "La relación entre el prestador y la institución fue dada de baja correctamente."
            });
        }
    }
}
