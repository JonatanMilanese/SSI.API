// ============================================================
// CONTROLLER: PrestadoresPrestacionesController
// ============================================================
// Propósito: Gestiona la relación N:N (muchos a muchos) entre
// Prestadores y Prestaciones médicas en el sistema SSI.
//
// ¿Qué es un PrestadorPrestacion?
//   Es el registro que certifica que el prestador X está
//   habilitado para ofrecer la prestación Y (ej: "consulta
//   cardiológica", "ecografía abdominal", "cirugía de rodilla").
//   Un prestador puede brindar múltiples prestaciones, y una
//   prestación puede ser ofrecida por múltiples prestadores.
//
// ¡CRÍTICO PARA EL EXAMEN!
//   Sin este registro, el sistema NO permite que un prestador
//   cree una solicitud de autorización para esa prestación.
//   Es decir: si el prestador 10 quiere pedir autorización
//   para una "ecografía abdominal" (idPrestacion=7), pero
//   NO existe un registro PrestadorPrestacion con idPrestador=10
//   e idPrestacion=7, el sistema rechazará la solicitud de
//   autorización. Este controller es la puerta de entrada para
//   habilitar o deshabilitar prestadores en cada prestación.
//
// Ruta base: api/prestadoresprestaciones
// [Route("api/[controller]")] → [controller] = "prestadoresprestaciones"
//
// Seguridad: [Authorize] en clase → JWT obligatorio para todos.
//            POST/PUT/DELETE → además requieren rol Administrador o Empleado.
//            Un Prestador puede CONSULTAR qué prestaciones tiene habilitadas
//            (GET) pero no puede auto-habilitarse en nuevas prestaciones.
// ============================================================

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SSI.API.DTOs.Common;
using SSI.API.DTOs.PrestadoresPrestaciones;
using SSI.API.Interfaces;

namespace SSI.API.Controllers
{
    // [ApiController]: activa validación automática de modelos y binding
    // automático de parámetros según la fuente ([FromBody], [FromQuery], etc.).
    [ApiController]
    // Ruta base: "api/prestadoresprestaciones" para todos los endpoints.
    [Route("api/[controller]")]
    // JWT obligatorio para cualquier request al controller.
    // Sin token válido → 401 Unauthorized automático de ASP.NET.
    [Authorize]
    public class PrestadoresPrestacionesController
        : ControllerBase
    {
        // Interfaz del servicio de negocio. La implementación concreta
        // es inyectada por el contenedor DI de ASP.NET en tiempo de ejecución.
        private readonly
            IPrestadorPrestacionService
            _service;

        // Constructor: ASP.NET resuelve la dependencia al crear el controller.
        public PrestadoresPrestacionesController(
            IPrestadorPrestacionService service)
        {
            _service = service;
        }

        // ------------------------------------------------------------
        // ENDPOINT 1: Listado paginado de PrestadorPrestaciones
        // ------------------------------------------------------------
        // Método HTTP : GET
        // Ruta        : GET api/prestadoresprestaciones
        // Acceso      : Cualquier usuario autenticado (todos los roles).
        //               Un auditor puede consultar qué prestaciones tiene
        //               habilitado cada prestador; un afiliado puede consultar
        //               si su prestador puede atenderlo para cierta prestación.
        // Respuestas  : 200 OK con PagedResponseDto<PrestadorPrestacionDto>
        //
        // Query string disponible:
        //   ?pagina=1            → página actual (default 1)
        //   ?tamanioPagina=10    → registros por página (default 10)
        //   ?buscar=cardio       → filtra por nombre del prestador o prestación
        //   ?incluirInactivos=false → si true incluye relaciones dadas de baja
        //
        // Ejemplo: GET api/prestadoresprestaciones?buscar=ecografia&pagina=1
        [HttpGet]
        public async Task<
            ActionResult<
                PagedResponseDto<
                    PrestadorPrestacionDto>>>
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
            // Delega al servicio la consulta paginada con filtros.
            var resultado =
                await _service
                    .ObtenerPaginadoAsync(
                        pagina,
                        tamanioPagina,
                        buscar,
                        incluirInactivos);

            // 200 OK. La lista puede estar vacía sin ser un error.
            return Ok(resultado);
        }

        // ------------------------------------------------------------
        // ENDPOINT 2: Obtener un PrestadorPrestacion por ID
        // ------------------------------------------------------------
        // Método HTTP : GET
        // Ruta        : GET api/prestadoresprestaciones/{id}
        // Acceso      : Cualquier usuario autenticado.
        // Respuestas  : 200 OK con PrestadorPrestacionDto
        //               404 NotFound si no existe
        //
        // Este endpoint permite consultar los detalles de una relación
        // específica: qué prestador, qué prestación, desde cuándo, estado.
        //
        // También es usado internamente por CreatedAtAction para construir
        // el header Location en la respuesta 201 del POST.
        //
        // Ejemplo: GET api/prestadoresprestaciones/88
        [HttpGet("{id:int}")]
        public async Task<
            ActionResult<
                PrestadorPrestacionDto>>
            ObtenerPorId(int id)
        {
            var relacion =
                await _service
                    .ObtenerPorIdAsync(id);

            // null → no existe el registro en la BD → 404 NotFound.
            if (relacion is null)
            {
                return NotFound(new
                {
                    mensaje =
                        "No se encontró la relación entre el prestador y la prestación."
                });
            }

            // 200 OK: retorna el DTO de la relación encontrada.
            return Ok(relacion);
        }

        // ------------------------------------------------------------
        // ENDPOINT 3: Habilitar una Prestación para un Prestador (POST)
        // ------------------------------------------------------------
        // Método HTTP : POST
        // Ruta        : POST api/prestadoresprestaciones
        // Acceso      : Solo Administrador o Empleado.
        //               Motivo: habilitar a un prestador en una prestación
        //               es una acción de backoffice de la obra social.
        //               Un prestador no puede auto-habilitarse.
        // Respuestas  : 201 Created con PrestadorPrestacionDto
        //               404 NotFound si idPrestador o idPrestacion no existen
        //               409 Conflict si la relación ya existe (duplicado activo)
        //
        // Body esperado (JSON, PrestadorPrestacionCreateDto):
        //   {
        //     "idPrestador": 10,
        //     "idPrestacion": 7
        //   }
        //   Pueden incluirse campos adicionales según el DTO (ej: fecha de vigencia).
        //
        // Efecto en el sistema:
        //   Una vez creado este registro, el prestador podrá crear
        //   solicitudes de autorización para esa prestación.
        //   Antes de este registro, cualquier intento será rechazado
        //   en el módulo de autorizaciones.
        [Authorize(
            Roles =
                "Administrador,Empleado")]
        [HttpPost]
        public async Task<
            ActionResult<
                PrestadorPrestacionDto>>
            Crear(
                [FromBody]
                PrestadorPrestacionCreateDto dto)
        {
            // El servicio valida que el prestador y la prestación existan,
            // que no haya duplicados activos, y crea el registro en la BD.
            var resultado =
                await _service.CrearAsync(dto);

            // Patrón de inspección del mensaje de error para elegir HTTP code.
            if (resultado.Error is not null)
            {
                // "No se encontró" → el prestador o la prestación no existen.
                // El sistema no puede crear una relación con entidades inexistentes.
                // → 404 NotFound.
                if (resultado.Error.Contains(
                    "No se encontró"))
                {
                    return NotFound(new
                    {
                        mensaje =
                            resultado.Error
                    });
                }

                // Otro error (ej: "el prestador ya tiene habilitada esa prestación")
                // → 409 Conflict. No se puede crear un duplicado.
                return Conflict(new
                {
                    mensaje =
                        resultado.Error
                });
            }

            // 201 Created: la habilitación fue creada exitosamente.
            // Header Location: api/prestadoresprestaciones/{nuevoId}
            // Body: el DTO del registro creado.
            return CreatedAtAction(
                nameof(ObtenerPorId),
                new
                {
                    id = resultado
                        .PrestadorPrestacion!
                        .IdPrestadorPrestacion
                },
                resultado
                    .PrestadorPrestacion);
        }

        // ------------------------------------------------------------
        // ENDPOINT 4: Actualizar una relación PrestadorPrestacion
        // ------------------------------------------------------------
        // Método HTTP : PUT
        // Ruta        : PUT api/prestadoresprestaciones/{id}
        // Acceso      : Solo Administrador o Empleado.
        // Respuestas  : 200 OK con PrestadorPrestacionDto actualizado
        //               404 NotFound si el id no existe
        //               409 Conflict si la actualización viola restricciones
        //
        // Body esperado (JSON, PrestadorPrestacionUpdateDto):
        //   {
        //     "idPrestador": 10,
        //     "idPrestacion": 12     ← puede cambiarse la prestación
        //   }
        //
        // Caso de uso típico: corregir un error de carga (se asoció al
        // prestador con la prestación equivocada). O actualizar campos
        // adicionales como fechas de vigencia.
        //
        // Impacto: cambiar la prestación asociada puede habilitarle al
        // prestador la posibilidad de crear autorizaciones de otra prestación
        // (y quitarle la de la anterior si se da de baja la vieja relación).
        [Authorize(
            Roles =
                "Administrador,Empleado")]
        [HttpPut("{id:int}")]
        public async Task<
            ActionResult<
                PrestadorPrestacionDto>>
            Actualizar(
                int id,
                [FromBody]
                PrestadorPrestacionUpdateDto dto)
        {
            // id desde la ruta URL, dto desde el body JSON.
            var resultado =
                await _service
                    .ActualizarAsync(id, dto);

            // Inspección de error para código HTTP.
            if (resultado.Error is not null)
            {
                // El registro a modificar no existe → 404.
                if (resultado.Error.Contains(
                    "No se encontró"))
                {
                    return NotFound(new
                    {
                        mensaje =
                            resultado.Error
                    });
                }

                // Conflicto de negocio → 409.
                return Conflict(new
                {
                    mensaje =
                        resultado.Error
                });
            }

            // 200 OK: retorna el DTO con los datos actualizados.
            return Ok(
                resultado
                    .PrestadorPrestacion);
        }

        // ------------------------------------------------------------
        // ENDPOINT 5: Deshabilitar una Prestación de un Prestador (DELETE)
        // ------------------------------------------------------------
        // Método HTTP : DELETE
        // Ruta        : DELETE api/prestadoresprestaciones/{id}
        // Acceso      : Solo Administrador o Empleado.
        // Respuestas  : 200 OK con mensaje de confirmación
        //               404 NotFound si el id no existe
        //               409 Conflict si hay restricción que impide la baja
        //
        // Efecto CRÍTICO en el sistema:
        //   Al dar de baja este registro, el prestador pierde la
        //   habilitación para crear autorizaciones de esa prestación.
        //   Si el prestador intenta solicitar una autorización de esa
        //   prestación después de la baja, el sistema la rechazará.
        //
        // La baja es generalmente lógica (marca Activo=false) para
        // preservar el historial de habilitaciones.
        [Authorize(
            Roles =
                "Administrador,Empleado")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult>
            Eliminar(int id)
        {
            // El servicio retorna Exito (bool) y Error (string? nullable).
            var resultado =
                await _service
                    .EliminarAsync(id);

            // Exito = false → la baja no pudo realizarse.
            if (!resultado.Exito)
            {
                // ?. → null-conditional operator: si Error es null, no llama Contains.
                // == true → necesario porque ?. retorna bool? (nullable bool),
                //            no bool; la comparación con true "desenvuelve" el nullable.
                if (resultado.Error?.Contains(
                    "No se encontró") == true)
                {
                    // El registro con ese id no existe en la BD → 404.
                    return NotFound(new
                    {
                        mensaje =
                            resultado.Error
                    });
                }

                // Otro error (ej: restricción de integridad referencial) → 409.
                return Conflict(new
                {
                    mensaje =
                        resultado.Error
                });
            }

            // 200 OK: la baja fue exitosa. El prestador ya no puede
            // crear autorizaciones para esa prestación.
            return Ok(new
            {
                mensaje =
                    "La relación entre el prestador y la prestación fue dada de baja correctamente."
            });
        }
    }
}
