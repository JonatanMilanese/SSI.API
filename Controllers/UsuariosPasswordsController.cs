// ============================================================
// CONTROLLER: UsuariosPasswordsController
// ============================================================
// Propósito: Expone dos operaciones relacionadas con contraseñas
// de usuarios del sistema SSI:
//
//   1. CambiarPasswordPropia: el usuario autenticado cambia su
//      propia contraseña. Debe conocer la contraseña actual.
//
//   2. ResetearPassword: el Administrador resetea la contraseña
//      de otro usuario sin necesitar la contraseña anterior.
//      Usado cuando el usuario olvidó su contraseña o por motivos
//      de seguridad (ej: sospecha de compromiso de cuenta).
//
// Diferencia clave entre los dos endpoints:
//   - CambiarPasswordPropia → el usuario es el actor; requiere
//     la contraseña anterior como verificación de identidad.
//   - ResetearPassword → el administrador es el actor; NO requiere
//     la contraseña anterior; puede imponer una nueva directamente.
//
// Diseño de rutas: este controller NO usa [Route("api/[controller]")]
// a nivel de clase. En cambio, cada método define su ruta completa
// con [HttpPut("api/Usuarios/...")]. Esto permite que los endpoints
// de contraseñas queden bajo la ruta semántica "api/Usuarios/..."
// en lugar de "api/usuariospasswords/...", lo cual es más natural
// para el cliente que consume la API.
//
// Rutas expuestas:
//   PUT api/Usuarios/cambiar-password        → CambiarPasswordPropia
//   PUT api/Usuarios/{id}/reset-password     → ResetearPassword
//
// Diferencia con el patrón del resto de controllers:
//   Este controller captura errores mediante try/catch en lugar de
//   inspeccionar strings. El servicio lanza excepciones tipadas:
//     - KeyNotFoundException     → 404 NotFound
//     - InvalidOperationException → 400 BadRequest
//     - UnauthorizedAccessException → 403 Forbidden
//   Esto es una variante válida del mismo principio: el servicio
//   comunica el tipo de error y el controller elige el HTTP code.
// ============================================================

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SSI.API.DTOs.Usuarios;
using SSI.API.Interfaces;

// System.Security.Claims: necesario para ClaimTypes.NameIdentifier.
// Los JWT de ASP.NET almacenan el id del usuario en el claim
// "NameIdentifier" (sub en JWT estándar). Se usa para saber
// quién está haciendo el request.

namespace SSI.API.Controllers
{
    // [ApiController]: habilita validación automática de modelos y
    // binding automático. Sin este atributo, ModelState.IsValid
    // siempre sería true y las DataAnnotations no se aplicarían.
    [ApiController]
    // NOTA: NO hay [Route] a nivel de clase.
    // Cada método define su ruta completa en el atributo [HttpPut(...)].
    // Esto permite rutas semánticamente bajo "api/Usuarios/" aunque el
    // controller se llame "UsuariosPasswordsController".
    public class UsuariosPasswordsController
        : ControllerBase
    {
        // Servicio de contraseñas inyectado por DI.
        // Contiene la lógica: verificar password anterior, hashear
        // la nueva contraseña, actualizar en la BD, etc.
        private readonly IUsuarioPasswordService
            _service;

        // Constructor: ASP.NET inyecta la implementación concreta
        // de IUsuarioPasswordService registrada en Program.cs.
        public UsuariosPasswordsController(
            IUsuarioPasswordService service)
        {
            _service = service;
        }

        /*
         * Cualquier usuario autenticado puede modificar
         * su propia contraseña.
         */
        // ------------------------------------------------------------
        // ENDPOINT 1: Cambiar la propia contraseña
        // ------------------------------------------------------------
        // Método HTTP : PUT
        // Ruta        : PUT api/Usuarios/cambiar-password
        // Acceso      : Cualquier usuario autenticado ([Authorize] sin rol).
        //               Todo rol (Afiliado, Prestador, Empleado, etc.) puede
        //               cambiar su propia contraseña.
        // Respuestas  : 200 OK → contraseña cambiada exitosamente
        //               400 BadRequest → validación del DTO falla o la
        //                   contraseña anterior es incorrecta
        //               401 Unauthorized → token inválido o ausente, o no
        //                   se pudo extraer el id del token
        //               404 NotFound → el usuario no existe (caso raro,
        //                   implicaría inconsistencia en la BD)
        //
        // Body esperado (JSON, UsuarioCambiarPasswordDto):
        //   {
        //     "passwordActual": "miPasswordVieja123",
        //     "nuevaPassword": "miPasswordNueva456",
        //     "confirmarPassword": "miPasswordNueva456"
        //   }
        //
        // Seguridad del flujo:
        //   1. El JWT identifica quién hace el request (idUsuario del claim).
        //   2. El servicio verifica que passwordActual coincida con el hash
        //      almacenado → previene que alguien cambie tu contraseña si
        //      dejaste la sesión abierta.
        //   3. El servicio hashea nuevaPassword antes de guardarla.
        //   4. Nunca se almacenan contraseñas en texto plano.
        [Authorize]
        [HttpPut("api/Usuarios/cambiar-password")]
        public async Task<IActionResult>
            CambiarPasswordPropia(
                [FromBody]
                UsuarioCambiarPasswordDto dto)
        {
            // Validación explícita del ModelState.
            // Con [ApiController], normalmente esto es automático para
            // rutas con [Route] en la clase. Como este controller no
            // tiene [Route] a nivel de clase, la validación automática
            // puede no aplicar, por eso se valida manualmente aquí.
            // ValidationProblem retorna 400 con detalles de cada campo inválido.
            if (!ModelState.IsValid)
            {
                return ValidationProblem(
                    ModelState);
            }

            // Extracción del id del usuario desde el JWT.
            // User es la propiedad ClaimsPrincipal heredada de ControllerBase.
            // Representa al usuario autenticado actual.
            // ClaimTypes.NameIdentifier es el claim estándar que contiene
            // el id único del usuario (generalmente un GUID o int como string).
            var idUsuario =
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier);

            // Verificación defensiva: si el claim no está en el token
            // (lo cual no debería ocurrir con un JWT bien configurado),
            // retornamos 401. Esto previene errores en el servicio.
            if (string.IsNullOrWhiteSpace(idUsuario))
            {
                return Unauthorized(
                    new
                    {
                        mensaje =
                            "No se pudo identificar " +
                            "al usuario autenticado."
                    });
            }

            // Se delega al servicio pasando el id extraído del JWT y el DTO.
            // El servicio se encarga de validar la contraseña actual y hacer
            // el cambio de forma segura (hashing, etc.).
            try
            {
                await _service
                    .CambiarPasswordPropiaAsync(
                        idUsuario,
                        dto);

                // 200 OK: contraseña cambiada exitosamente.
                // No se retorna la contraseña nueva (por seguridad).
                return Ok(
                    new
                    {
                        mensaje =
                            "La contraseña fue modificada " +
                            "correctamente."
                    });
            }
            // KeyNotFoundException: el servicio no encontró al usuario con ese id.
            // Caso raro (el usuario está en el JWT pero no en la BD).
            // → 404 NotFound.
            catch (KeyNotFoundException ex)
            {
                return NotFound(
                    new
                    {
                        mensaje = ex.Message
                    });
            }
            // InvalidOperationException: la contraseña actual ingresada es
            // incorrecta, o la nueva contraseña no cumple la política de seguridad
            // (ej: mínimo 8 caracteres, debe tener mayúsculas, etc.).
            // → 400 BadRequest (error del cliente, no del servidor).
            catch (InvalidOperationException ex)
            {
                return BadRequest(
                    new
                    {
                        mensaje = ex.Message
                    });
            }
        }

        /*
         * Solo el Administrador puede restablecer
         * la contraseña de otro usuario.
         */
        // ------------------------------------------------------------
        // ENDPOINT 2: Resetear la contraseña de otro usuario (admin)
        // ------------------------------------------------------------
        // Método HTTP : PUT
        // Ruta        : PUT api/Usuarios/{id}/reset-password
        // Acceso      : SOLO rol Administrador.
        //               [Authorize(Roles="Administrador")] restringe a ese rol.
        //               Un Empleado, Afiliado o Prestador autenticado recibirá
        //               403 Forbidden si intenta llamar este endpoint.
        // Respuestas  : 200 OK → contraseña restablecida exitosamente
        //               400 BadRequest → validación del DTO falla o la nueva
        //                   contraseña no cumple política de seguridad
        //               401 Unauthorized → token inválido o ausente
        //               403 Forbidden → el administrador no tiene permisos
        //                   suficientes para resetear ESE usuario específico
        //                   (ej: no puede resetear a otro Administrador)
        //               404 NotFound → el usuario objetivo no existe
        //
        // Parámetro de ruta:
        //   {id} → string (GUID) del usuario cuya contraseña se va a resetear.
        //          A diferencia de otros controllers que usan {id:int}, aquí
        //          es string porque los usuarios de ASP.NET Identity usan GUID.
        //
        // Body esperado (JSON, UsuarioResetPasswordDto):
        //   {
        //     "nuevaPassword": "PasswordTemporal123!",
        //     "confirmarPassword": "PasswordTemporal123!"
        //   }
        //   NOTA: NO se requiere la contraseña actual. El admin puede imponer
        //   una nueva contraseña directamente. Esto es el "reset" vs "change".
        //
        // Por qué se pasa el idAdministrador al servicio:
        //   El servicio necesita saber quién realiza el reset para:
        //   a) Registrar la auditoría (quién hizo el cambio y cuándo).
        //   b) Aplicar reglas de negocio (ej: un Administrador no puede
        //      resetear la contraseña de otro Administrador de igual o mayor
        //      jerarquía → se lanza UnauthorizedAccessException → 403).
        [Authorize(Roles = "Administrador")]
        [HttpPut("api/Usuarios/{id}/reset-password")]
        public async Task<IActionResult>
            ResetearPassword(
                string id,
                [FromBody]
                UsuarioResetPasswordDto dto)
        {
            // Validación manual del ModelState (mismo motivo que en CambiarPasswordPropia:
            // sin [Route] a nivel de clase, la validación automática puede no aplicar).
            if (!ModelState.IsValid)
            {
                return ValidationProblem(
                    ModelState);
            }

            // Extrae el id del Administrador que ejecuta el reset desde su JWT.
            // Se necesita para auditoría y para las reglas de negocio del servicio.
            var idAdministrador =
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier);

            // Verificación defensiva: si el claim no está presente, el JWT
            // podría estar mal configurado. Se retorna 401.
            if (string.IsNullOrWhiteSpace(
                    idAdministrador))
            {
                return Unauthorized(
                    new
                    {
                        mensaje =
                            "No se pudo identificar " +
                            "al Administrador autenticado."
                    });
            }

            // Se delega al servicio con:
            //   id           → GUID del usuario objetivo (de la URL)
            //   dto          → nueva contraseña (del body)
            //   idAdministrador → GUID del admin que ejecuta (del JWT)
            try
            {
                await _service
                    .ResetearPasswordAsync(
                        id,
                        dto,
                        idAdministrador);

                // 200 OK: la contraseña fue restablecida.
                // Se notifica al admin; el usuario deberá usar la nueva
                // contraseña temporal en su próximo login.
                return Ok(
                    new
                    {
                        mensaje =
                            "La contraseña del usuario fue " +
                            "restablecida correctamente."
                    });
            }
            // KeyNotFoundException: el usuario con el id de la URL no existe en la BD.
            // → 404 NotFound.
            catch (KeyNotFoundException ex)
            {
                return NotFound(
                    new
                    {
                        mensaje = ex.Message
                    });
            }
            // UnauthorizedAccessException: el admin no tiene permiso para resetear
            // la contraseña de ESE usuario específico (ej: no puede resetear a otro
            // admin de igual rango, o se intentó resetear la propia contraseña).
            // StatusCodes.Status403Forbidden = 403.
            // StatusCode(int, object) permite retornar cualquier código HTTP con body.
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(
                    StatusCodes.Status403Forbidden,
                    new
                    {
                        mensaje = ex.Message
                    });
            }
            // InvalidOperationException: la nueva contraseña no cumple la política
            // de seguridad (longitud mínima, complejidad, etc.).
            // → 400 BadRequest (error de validación del cliente).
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
