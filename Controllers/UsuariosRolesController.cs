// ============================================================
// CONTROLLER: UsuariosRolesController
// ============================================================
// Propósito: Permite cambiar el rol de un usuario del sistema SSI.
// Es el mecanismo de administración de permisos: al asignar un rol
// diferente, el usuario cambia sus capacidades dentro del sistema.
//
// Roles disponibles en SSI:
//   - Afiliado     → puede consultar autorizaciones propias, etc.
//   - Prestador    → puede crear solicitudes de autorización
//   - Empleado     → puede gestionar afiliados, prestadores, instituciones
//   - Auditor      → puede auditar autorizaciones, aprobar/rechazar
//   - Administrador → gestión general del sistema, usuarios, roles
//
// Restricciones de negocio IMPORTANTES (aplicadas en el servicio):
//   Un Administrador NO puede asignar cualquier rol libremente.
//   Las reglas exactas se delegan al servicio (IUsuarioRolService),
//   que implementa la lógica de autorización granular:
//     - Un Administrador puede asignar Afiliado, Prestador, Empleado.
//     - Asignar rol Administrador a otro usuario puede estar restringido.
//     - Un Administrador no debería poder modificar el rol de otro
//       Administrador de igual jerarquía.
//   Si alguna de estas reglas se viola → UnauthorizedAccessException → 403.
//
// Diseño de rutas: al igual que UsuariosPasswordsController, NO usa
// [Route] a nivel de clase. El único método define su ruta completa:
//   PUT api/Usuarios/{id}/rol
// Esto mantiene coherencia semántica: todas las operaciones sobre un
// usuario quedan bajo "api/Usuarios/{id}/...".
//
// Seguridad a nivel de clase:
//   [Authorize(Roles = "Administrador")] → TODO el controller está
//   restringido a Administradores. Cualquier otro rol recibe 403.
//   Esta es la capa de seguridad más restrictiva: se aplica antes
//   de que el método siquiera se ejecute.
// ============================================================

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SSI.API.DTOs.Usuarios;
using SSI.API.Interfaces;

// System.Security.Claims: para leer ClaimTypes.NameIdentifier del JWT.
// El id del Administrador se necesita para auditoría y para las
// reglas de negocio del servicio.

namespace SSI.API.Controllers
{
    // [ApiController]: habilita validación automática de modelos y
    // binding automático de parámetros.
    [ApiController]
    // [Authorize(Roles = "Administrador")] a nivel de CLASE:
    //   - Restringe TODO el controller a usuarios con rol Administrador.
    //   - Un usuario autenticado con cualquier otro rol (Afiliado, Prestador,
    //     Empleado, Auditor) recibe 403 Forbidden automáticamente.
    //   - Un usuario no autenticado recibe 401 Unauthorized.
    //   - Esta es la autorización más restrictiva de todos los controllers
    //     que viste: un Empleado puede gestionar afiliados/planes, pero NO
    //     puede cambiar roles de usuarios.
    [Authorize(Roles = "Administrador")]
    public class UsuariosRolesController
        : ControllerBase
    {
        // Servicio de roles inyectado por DI.
        // Contiene la lógica de negocio para cambiar roles:
        // validar que el usuario objetivo existe, verificar que el
        // administrador tiene permiso para asignar ese rol específico,
        // actualizar el rol en la BD (ASP.NET Identity), etc.
        private readonly IUsuarioRolService
            _service;

        // Constructor: ASP.NET inyecta la implementación concreta de
        // IUsuarioRolService registrada en Program.cs.
        public UsuariosRolesController(
            IUsuarioRolService service)
        {
            _service = service;
        }

        // ------------------------------------------------------------
        // ENDPOINT ÚNICO: Cambiar el rol de un usuario
        // ------------------------------------------------------------
        // Método HTTP : PUT
        // Ruta        : PUT api/Usuarios/{id}/rol
        // Acceso      : SOLO Administrador (heredado de la clase).
        // Respuestas  : 200 OK con UsuarioDetalleDto (datos del usuario actualizado)
        //               400 BadRequest → validación del DTO falla o el rol
        //                   solicitado no existe en el sistema
        //               401 Unauthorized → token inválido/ausente o no se
        //                   pudo extraer el id del admin del JWT
        //               403 Forbidden → el admin no tiene permiso para asignar
        //                   ESE rol específico a ESE usuario
        //               404 NotFound → el usuario objetivo no existe
        //
        // Parámetro de ruta:
        //   {id} → string (GUID) del usuario al que se le cambia el rol.
        //          Es string porque ASP.NET Identity usa GUIDs para los usuarios.
        //          Ejemplo: "a1b2c3d4-e5f6-7890-abcd-ef1234567890"
        //
        // Body esperado (JSON, UsuarioCambiarRolDto):
        //   {
        //     "nuevoRol": "Empleado"
        //   }
        //   El campo nuevoRol debe ser uno de los roles válidos del sistema
        //   (Afiliado, Prestador, Empleado, Auditor, Administrador).
        //   Si el rol no existe → InvalidOperationException → 400.
        //
        // Retorno exitoso (UsuarioDetalleDto):
        //   El método retorna ActionResult<UsuarioDetalleDto> y en éxito
        //   retorna Ok(usuario) donde "usuario" es el DTO con los datos
        //   completos del usuario después del cambio de rol. Esto permite
        //   al frontend actualizar su vista sin hacer un GET extra.
        //
        // Flujo completo:
        //   1. [Authorize(Roles="Administrador")] filtra en ASP.NET.
        //   2. ModelState valida el DTO (nuevoRol no vacío, etc.).
        //   3. Se extrae el id del Administrador del JWT.
        //   4. Se llama al servicio que:
        //      a. Verifica que el usuario objetivo existe.
        //      b. Verifica que el admin puede asignar ese rol.
        //      c. Cambia el rol en ASP.NET Identity.
        //      d. Retorna el DTO del usuario actualizado.
        //   5. Se retorna 200 OK con el DTO.
        [HttpPut("api/Usuarios/{id}/rol")]
        public async Task<
            ActionResult<UsuarioDetalleDto>>
            CambiarRol(
                string id,
                [FromBody] UsuarioCambiarRolDto dto)
        {
            // Validación manual del ModelState.
            // Sin [Route] a nivel de clase, la validación automática
            // de [ApiController] puede no aplicar para las rutas de
            // este controller. Se valida explícitamente.
            // ValidationProblem retorna 400 con el detalle de cada
            // error de validación en formato ProblemDetails.
            if (!ModelState.IsValid)
            {
                return ValidationProblem(
                    ModelState);
            }

            // Extracción del id del Administrador desde el JWT.
            // User → ClaimsPrincipal del usuario autenticado actual.
            // ClaimTypes.NameIdentifier → claim con el GUID del usuario.
            // Se necesita para:
            //   a) Auditoría: registrar quién hizo el cambio.
            //   b) Lógica de negocio: aplicar restricciones sobre qué
            //      roles puede asignar el admin que ejecuta la acción.
            var idAdministrador =
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier);

            // Verificación defensiva: si el claim no está en el JWT
            // (configuración incorrecta del token), retornar 401.
            // En condiciones normales de producción esto no debería ocurrir.
            if (string.IsNullOrWhiteSpace(
                    idAdministrador))
            {
                return Unauthorized(
                    new
                    {
                        mensaje =
                            "No se pudo identificar al " +
                            "Administrador autenticado."
                    });
            }

            // Se delega al servicio con tres argumentos:
            //   id               → GUID del usuario objetivo (de la URL)
            //   dto              → nuevo rol a asignar (del body JSON)
            //   idAdministrador  → GUID del admin que ejecuta (del JWT)
            try
            {
                var usuario =
                    await _service.CambiarRolAsync(
                        id,
                        dto,
                        idAdministrador);

                // 200 OK: el rol fue cambiado exitosamente.
                // Se retorna el UsuarioDetalleDto con los datos actualizados
                // del usuario, incluyendo el nuevo rol asignado.
                return Ok(usuario);
            }
            // KeyNotFoundException: el usuario con el id de la URL no existe en la BD.
            // Puede ocurrir si el GUID es inválido o el usuario fue eliminado.
            // → 404 NotFound.
            catch (KeyNotFoundException ex)
            {
                return NotFound(
                    new
                    {
                        mensaje = ex.Message
                    });
            }
            // UnauthorizedAccessException: el servicio determinó que el Administrador
            // no tiene permiso para asignar ESE rol a ESE usuario.
            // Ejemplos de reglas que podrían lanzar esta excepción:
            //   - Un admin intenta asignarse a sí mismo un rol (circular).
            //   - Un admin intenta cambiar el rol de otro Administrador.
            //   - Se intenta asignar un rol de mayor jerarquía sin suficiente rango.
            // StatusCodes.Status403Forbidden = 403.
            // Se usa StatusCode(int, object) porque Forbid() no acepta body.
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(
                    StatusCodes.Status403Forbidden,
                    new
                    {
                        mensaje = ex.Message
                    });
            }
            // InvalidOperationException: el rol solicitado en el DTO no es válido
            // (ej: "nuevoRol": "SuperAdmin" que no existe en el sistema).
            // O el usuario ya tiene ese rol y no es necesario cambiarlo.
            // → 400 BadRequest (error del cliente: datos incorrectos).
            catch (InvalidOperationException ex)
            {
                return BadRequest(
                    new
                    {
                        mensaje = ex.Message
                    });
            }
        }
    }
}
