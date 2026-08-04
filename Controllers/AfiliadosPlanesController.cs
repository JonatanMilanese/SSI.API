// ============================================================
// CONTROLLER: AfiliadosPlanesController
// ============================================================
// Propósito: Gestiona la relación entre un Afiliado y un Plan
// de cobertura médica dentro del sistema SSI (obra social).
//
// Un "AfiliadoPlan" es el registro que certifica que cierto
// afiliado está adherido a cierto plan durante un período
// determinado (FechaDesde / FechaHasta). Sin este vínculo el
// afiliado no tiene cobertura activa y no se le pueden aprobar
// autorizaciones.
//
// Ruta base: GET/POST → api/afiliadosplanes
//            GET/PUT/DELETE por id → api/afiliadosplanes/{id}
// [Route("api/[controller]")] reemplaza [controller] por el
// nombre de la clase sin el sufijo "Controller", resultando en
// "afiliadosplanes" (en minúsculas, ASP.NET normaliza).
//
// Seguridad general: [Authorize] a nivel de clase obliga a que
// TODOS los endpoints requieran un JWT válido en el header:
//   Authorization: Bearer <token>
// Si el token falta o es inválido → 401 Unauthorized automático.
// Algunos endpoints agregan restricción adicional por rol.
// ============================================================

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SSI.API.DTOs.AfiliadosPlanes;
using SSI.API.DTOs.Common;
using SSI.API.Interfaces;

namespace SSI.API.Controllers
{
    // [ApiController]: activa comportamientos automáticos de ASP.NET Web API:
    //   - Validación automática del ModelState (retorna 400 si el DTO no cumple
    //     las DataAnnotations sin necesitar código manual en el método).
    //   - Binding automático: [FromBody], [FromQuery], [FromRoute] se infieren.
    //   - Respuestas de error estandarizadas (ProblemDetails RFC 7807).
    [ApiController]
    // [Route("api/[controller]")]: define el prefijo de ruta para todos los
    // métodos del controller. [controller] se resuelve como "afiliadosplanes".
    // Resultado: todos los endpoints quedan bajo "api/afiliadosplanes".
    [Route("api/[controller]")]
    // [Authorize] a nivel de clase: cualquier request a este controller debe
    // incluir un JWT Bearer válido. Si no lo incluye, ASP.NET retorna 401
    // antes de que el método siquiera se ejecute.
    [Authorize]
    public class AfiliadosPlanesController
        : ControllerBase
    {
        // Inyección de dependencia de la interfaz del servicio.
        // El controller NO accede a la base de datos directamente;
        // delega toda la lógica de negocio en IAfiliadoPlanService.
        // Esto sigue el principio de inversión de dependencias (DI).
        private readonly IAfiliadoPlanService
            _service;

        // Constructor: ASP.NET inyecta automáticamente la implementación
        // concreta de IAfiliadoPlanService registrada en Program.cs.
        public AfiliadosPlanesController(
            IAfiliadoPlanService service)
        {
            _service = service;
        }

        // ------------------------------------------------------------
        // ENDPOINT 1: Obtener listado paginado de AfiliadoPlanes
        // ------------------------------------------------------------
        // Método HTTP : GET
        // Ruta        : GET api/afiliadosplanes
        // Acceso      : Cualquier usuario autenticado (hereda [Authorize]
        //               de la clase). Roles: Afiliado, Prestador, Empleado,
        //               Administrador, Auditor.
        // Respuestas  : 200 OK con PagedResponseDto<AfiliadoPlanDto>
        //
        // Parámetros de query string (todos opcionales):
        //   ?pagina=1            → número de página (default 1)
        //   ?tamanioPagina=10    → registros por página (default 10)
        //   ?buscar=juan         → filtro de texto libre (nombre de afiliado, etc.)
        //   ?incluirInactivos=false → si true, incluye planes vencidos/dados de baja
        //
        // Ejemplo de llamada:
        //   GET api/afiliadosplanes?pagina=2&tamanioPagina=5&buscar=garcia
        //
        // PagedResponseDto contiene: Items (lista), TotalItems, Pagina,
        // TamanioPagina, TotalPaginas. Permite al cliente implementar
        // paginación sin traer todos los registros de la BD.
        [HttpGet]
        public async Task<
            ActionResult<
                PagedResponseDto<
                    AfiliadoPlanDto>>>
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
            // Delega al servicio la consulta paginada.
            // El servicio aplica filtros, ordenamiento y mapeo
            // de entidades de BD a DTOs de respuesta.
            var resultado =
                await _service
                    .ObtenerPaginadoAsync(
                        pagina,
                        tamanioPagina,
                        buscar,
                        incluirInactivos);

            // 200 OK: siempre retorna OK aunque la lista esté vacía.
            // Una lista vacía no es un error; es un resultado válido.
            return Ok(resultado);
        }

        // ------------------------------------------------------------
        // ENDPOINT 2: Obtener un AfiliadoPlan por su ID
        // ------------------------------------------------------------
        // Método HTTP : GET
        // Ruta        : GET api/afiliadosplanes/{id}
        // Acceso      : Cualquier usuario autenticado.
        // Respuestas  : 200 OK con AfiliadoPlanDto
        //               404 NotFound si el id no existe
        //
        // {id:int} es una restricción de ruta que ASP.NET valida:
        //   - Si se pasa un valor no entero (ej: "abc") → 400 automático.
        //   - Si se pasa un entero → llega al parámetro `int id`.
        //
        // Ejemplo: GET api/afiliadosplanes/42
        [HttpGet("{id:int}")]
        public async Task<
            ActionResult<AfiliadoPlanDto>>
            ObtenerPorId(int id)
        {
            var afiliadoPlan =
                await _service
                    .ObtenerPorIdAsync(id);

            // Si el servicio retorna null significa que no existe
            // ningún registro con ese id en la base de datos.
            // Se retorna 404 NotFound con un mensaje descriptivo.
            // El cuerpo de la respuesta es un objeto anónimo JSON:
            //   { "mensaje": "No se encontró la relación..." }
            if (afiliadoPlan is null)
            {
                return NotFound(new
                {
                    mensaje =
                        "No se encontró la relación entre el afiliado y el plan."
                });
            }

            // 200 OK: retorna el DTO con los datos del AfiliadoPlan.
            return Ok(afiliadoPlan);
        }

        // ------------------------------------------------------------
        // ENDPOINT 3: Crear un nuevo AfiliadoPlan
        // ------------------------------------------------------------
        // Método HTTP : POST
        // Ruta        : POST api/afiliadosplanes
        // Acceso      : Solo Administrador o Empleado.
        //               [Authorize(Roles="Administrador,Empleado")] SOBREESCRIBE
        //               el [Authorize] de la clase agregando restricción de rol.
        //               Un Afiliado o Prestador autenticado recibirá 403 Forbidden.
        // Respuestas  : 201 Created con AfiliadoPlanDto del registro creado
        //               400 BadRequest (validación del DTO falla)
        //               404 NotFound (afiliado o plan no existen)
        //               409 Conflict (el afiliado ya está en ese plan en esa vigencia)
        //
        // Body esperado (JSON, AfiliadoPlanCreateDto):
        //   {
        //     "idAfiliado": 5,
        //     "idPlan": 2,
        //     "fechaDesde": "2024-01-01",
        //     "fechaHasta": "2024-12-31"   ← null si vigencia indefinida
        //   }
        //
        // Por qué solo Administrador/Empleado:
        //   Asignar un plan a un afiliado es una acción administrativa.
        //   Un afiliado no puede auto-asignarse un plan de mayor cobertura.
        //   Los prestadores tampoco tienen injerencia en la administración
        //   de afiliados.
        [Authorize(
            Roles =
                "Administrador,Empleado")]
        [HttpPost]
        public async Task<
            ActionResult<AfiliadoPlanDto>>
            Crear(
                [FromBody]
                AfiliadoPlanCreateDto dto)
        {
            // El servicio intenta crear el registro y retorna un objeto
            // resultado que contiene: AfiliadoPlan (si éxito) o Error (string).
            var resultado =
                await _service.CrearAsync(dto);

            // Patrón de manejo de errores por inspección del string:
            // El servicio retorna un mensaje de error descriptivo; el controller
            // inspecciona ese texto para elegir el código HTTP apropiado.
            if (resultado.Error is not null)
            {
                // Si el mensaje contiene "No se encontró" significa que el
                // idAfiliado o el idPlan referenciados no existen en la BD.
                // → 404 NotFound (la entidad referenciada no existe).
                if (resultado.Error.Contains(
                    "No se encontró"))
                {
                    return NotFound(new
                    {
                        mensaje =
                            resultado.Error
                    });
                }

                // Cualquier otro error (ej: "ya existe una relación activa para
                // ese afiliado y plan en el período indicado") se considera
                // un conflicto de datos → 409 Conflict.
                return Conflict(new
                {
                    mensaje =
                        resultado.Error
                });
            }

            // 201 Created: la creación fue exitosa.
            // CreatedAtAction genera el header "Location" apuntando a la ruta
            // para obtener el recurso recién creado (ObtenerPorId con el nuevo id).
            // Ej: Location: api/afiliadosplanes/99
            // El body contiene el DTO del AfiliadoPlan creado.
            return CreatedAtAction(
                nameof(ObtenerPorId),
                new
                {
                    id = resultado
                        .AfiliadoPlan!
                        .IdAfiliadoPlan
                },
                resultado.AfiliadoPlan);
        }

        // ------------------------------------------------------------
        // ENDPOINT 4: Actualizar un AfiliadoPlan existente
        // ------------------------------------------------------------
        // Método HTTP : PUT
        // Ruta        : PUT api/afiliadosplanes/{id}
        // Acceso      : Solo Administrador o Empleado.
        // Respuestas  : 200 OK con AfiliadoPlanDto actualizado
        //               404 NotFound si el id no existe
        //               409 Conflict si la actualización genera inconsistencia
        //
        // Body esperado (JSON, AfiliadoPlanUpdateDto):
        //   {
        //     "idAfiliado": 5,          ← puede actualizarse
        //     "idPlan": 3,              ← puede cambiarse el plan
        //     "fechaDesde": "2024-06-01",
        //     "fechaHasta": "2025-05-31"
        //   }
        //
        // PUT es una actualización COMPLETA del recurso. Todos los campos
        // del DTO reemplazan los valores almacenados. Si un campo no viene
        // en el body, puede quedar en null (depende del DTO).
        //
        // Caso de uso típico: extender la vigencia de un plan (cambiar FechaHasta)
        // o corregir un error en la fecha de inicio.
        [Authorize(
            Roles =
                "Administrador,Empleado")]
        [HttpPut("{id:int}")]
        public async Task<
            ActionResult<AfiliadoPlanDto>>
            Actualizar(
                int id,
                [FromBody]
                AfiliadoPlanUpdateDto dto)
        {
            // El id viene de la ruta (URL) y el dto viene del body (JSON).
            // Se pasan ambos al servicio para que localice el registro por id
            // y aplique los cambios del dto.
            var resultado =
                await _service
                    .ActualizarAsync(id, dto);

            // Mismo patrón de inspección de error que en Crear.
            if (resultado.Error is not null)
            {
                // "No se encontró" → el AfiliadoPlan con ese id no existe → 404.
                if (resultado.Error.Contains(
                    "No se encontró"))
                {
                    return NotFound(new
                    {
                        mensaje =
                            resultado.Error
                    });
                }

                // Otro error → conflicto de datos → 409.
                return Conflict(new
                {
                    mensaje =
                        resultado.Error
                });
            }

            // 200 OK: actualización exitosa, retorna el DTO con los datos actualizados.
            return Ok(
                resultado.AfiliadoPlan);
        }

        // ------------------------------------------------------------
        // ENDPOINT 5: Dar de baja un AfiliadoPlan (eliminación lógica)
        // ------------------------------------------------------------
        // Método HTTP : DELETE
        // Ruta        : DELETE api/afiliadosplanes/{id}
        // Acceso      : Solo Administrador o Empleado.
        // Respuestas  : 200 OK con mensaje de confirmación
        //               404 NotFound si el id no existe
        //               409 Conflict si hay una restricción que impide la baja
        //
        // Importante: "Eliminar" en SSI generalmente es una BAJA LÓGICA,
        // es decir se marca el registro como inactivo (Activo = false o
        // FechaHasta = hoy) en lugar de borrarlo físicamente de la BD.
        // Esto preserva el historial de coberturas del afiliado.
        //
        // IActionResult (en lugar de ActionResult<T>) se usa cuando el
        // endpoint puede retornar distintos tipos de cuerpo según el resultado
        // (en este caso: objeto con mensaje en éxito, objeto con error en fallo).
        [Authorize(
            Roles =
                "Administrador,Empleado")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult>
            Eliminar(int id)
        {
            // El servicio retorna un resultado genérico con Exito (bool) y Error (string?).
            var resultado =
                await _service
                    .EliminarAsync(id);

            // Si Exito es false, hubo un problema al intentar dar de baja.
            if (!resultado.Exito)
            {
                // Operador ?. (null-conditional): evita NullReferenceException
                // si resultado.Error es null. Si es null, Contains no se llama
                // y la comparación retorna false.
                if (resultado.Error?.Contains(
                    "No se encontró") == true)
                {
                    // El registro no existe → 404.
                    return NotFound(new
                    {
                        mensaje =
                            resultado.Error
                    });
                }

                // Otro error (ej: ya está inactivo, o tiene dependencias) → 409.
                return Conflict(new
                {
                    mensaje =
                        resultado.Error
                });
            }

            // 200 OK: la baja se realizó correctamente.
            // Se retorna un mensaje confirmatorio en el body.
            // Nota: algunos diseños REST prefieren 204 NoContent para DELETE,
            // pero aquí se eligió 200 con mensaje para mejor UX en el frontend.
            return Ok(new
            {
                mensaje =
                    "La relación entre el afiliado y el plan fue dada de baja correctamente."
            });
        }
    }
}

