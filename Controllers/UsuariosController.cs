// ============================================================
// UsuariosController - ABM de usuarios del sistema
// ============================================================
// Gestiona el alta, consulta, modificación, baja y reactivación
// de los usuarios que operan el sistema SSI.
// Los usuarios se almacenan en ASP.NET Core Identity (tabla AspNetUsers).
//
// Roles permitidos en toda la clase: Administrador y Empleado.
// Diferencia clave entre ambos roles:
//   - Administrador: puede asignar cualquier rol, incluyendo "Administrador"
//   - Empleado: puede crear y administrar usuarios pero NO puede asignar
//     el rol Administrador ni operar sobre usuarios con ese rol.
//     Esto se controla en el SERVICE, que recibe el flag esAdministrador=false
//     cuando el solicitante es un Empleado.
//
// BAJA LÓGICA:
//   El DELETE (DarDeBaja) no elimina el usuario de Identity.
//   Marca el usuario como inactivo. Esto preserva el historial de
//   autorizaciones y operaciones asociadas al usuario.
//   Existe un endpoint separado (PUT /reactivar) para revertir la baja.
//
// Manejo de errores:
//   Este controller usa try/catch con excepciones tipadas en lugar
//   del patrón resultado.Error. Las excepciones permiten al servicio
//   comunicar errores sin acoplar el tipo de retorno al estado HTTP.
// ============================================================

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SSI.API.DTOs.Common;
using SSI.API.DTOs.Usuarios;
using SSI.API.Interfaces;

namespace SSI.API.Controllers
{
    // [Authorize(Roles = "Administrador,Empleado")] a nivel de clase:
    // TODOS los endpoints requieren token y uno de esos dos roles.
    // No hay endpoints públicos en este controller.
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(
        Roles =
            "Administrador,Empleado")]
    public class UsuariosController
        : ControllerBase
    {
        // Servicio de usuarios: encapsula la interacción con Identity
        // (UserManager, RoleManager) y la lógica de negocio de SSI.
        private readonly IUsuarioService _service;

        // Inyección de dependencia del servicio de usuarios.
        public UsuariosController(
            IUsuarioService service)
        {
            _service = service;
        }

        // --------------------------------------------------------
        // GET api/usuarios?pagina=1&tamanioPagina=10&buscar=...&rol=...&incluirInactivos=false
        // --------------------------------------------------------
        // Lista usuarios con paginación y filtros.
        // El filtro por 'rol' permite listar todos los usuarios de un
        // rol específico (ej.: ver todos los Auditores).
        // Por defecto muestra solo usuarios activos.
        [HttpGet]
        public async Task<ActionResult<
            PagedResponseDto<UsuarioDto>>>
            ObtenerPaginado(
                [FromQuery] int pagina = 1,
                [FromQuery] int tamanioPagina = 10,
                [FromQuery] string? buscar = null,
                [FromQuery] string? rol = null,
                [FromQuery] bool incluirInactivos =
                    false)
        {
            // El servicio consulta Identity y aplica los filtros.
            // UsuarioDto incluye datos básicos sin la contraseña.
            var resultado =
                await _service
                    .ObtenerPaginadoAsync(
                        pagina,
                        tamanioPagina,
                        buscar,
                        rol,
                        incluirInactivos);

            return Ok(resultado);
        }

        // --------------------------------------------------------
        // GET api/usuarios/{id}
        // --------------------------------------------------------
        // El id del usuario en Identity es un GUID (string), no int.
        // Devuelve UsuarioDetalleDto, que incluye los roles asignados
        // y datos extendidos que no están en UsuarioDto.
        [HttpGet("{id}")]
        public async Task<
            ActionResult<UsuarioDetalleDto>>
            ObtenerPorId(
                string id)
        {
            // Si no existe → el servicio devuelve null → 404.
            var usuario =
                await _service
                    .ObtenerPorIdAsync(id);

            if (usuario is null)
            {
                return NotFound(
                    new
                    {
                        mensaje =
                            "No se encontró el usuario."
                    });
            }

            return Ok(usuario);
        }

        // --------------------------------------------------------
        // POST api/usuarios
        // --------------------------------------------------------
        // Crea un nuevo usuario en ASP.NET Core Identity.
        // El servicio usa UserManager.CreateAsync() internamente.
        //
        // ¿Por qué Empleado puede crear usuarios pero no asignar roles?
        // El flag "esAdministrador" se evalúa en el SERVICE:
        //   - Si esAdministrador=true (quien llama es Admin): puede
        //     asignar cualquier rol, incluido Administrador.
        //   - Si esAdministrador=false (quien llama es Empleado): solo
        //     puede crear usuarios con roles operativos (Prestador,
        //     Afiliado, Auditor, Empleado), no Administrador.
        // Esto implementa el principio de separación de privilegios.
        [HttpPost]
        public async Task<
            ActionResult<UsuarioDetalleDto>>
            Crear(
                [FromBody] UsuarioCreateDto dto)
        {
            // Validación del modelo antes de llamar al servicio.
            // UsuarioCreateDto tiene anotaciones como [Required], [EmailAddress].
            if (!ModelState.IsValid)
            {
                return ValidationProblem(
                    ModelState);
            }

            try
            {
                // Se pasa User.IsInRole("Administrador") como flag para que
                // el servicio sepa si el solicitante tiene privilegio completo.
                var usuario =
                    await _service.CrearAsync(
                        dto,
                        User.IsInRole(
                            "Administrador"));

                // 201 Created con Location: api/usuarios/{id}
                return CreatedAtAction(
                    nameof(ObtenerPorId),
                    new
                    {
                        id = usuario.Id
                    },
                    usuario);
            }
            catch (UnauthorizedAccessException ex)
            {
                // El Empleado intentó asignar un rol que no le está permitido.
                // Identity usa excepciones tipadas para comunicar este tipo de error.
                return StatusCode(
                    StatusCodes.Status403Forbidden,
                    new
                    {
                        mensaje = ex.Message
                    });
            }
            catch (InvalidOperationException ex)
            {
                // El email ya existe, la contraseña no cumple la política,
                // u otra violación de las reglas de Identity.
                return BadRequest(
                    new
                    {
                        mensaje = ex.Message
                    });
            }
        }

        // --------------------------------------------------------
        // PUT api/usuarios/{id}
        // --------------------------------------------------------
        // Actualiza datos de un usuario existente.
        // Al igual que en Crear, el flag esAdministrador controla si
        // el solicitante puede modificar el rol del usuario.
        // Un Empleado puede actualizar datos personales pero no cambiar
        // el rol de un usuario a Administrador.
        [HttpPut("{id}")]
        public async Task<
            ActionResult<UsuarioDetalleDto>>
            Actualizar(
                string id,
                [FromBody] UsuarioUpdateDto dto)
        {
            if (!ModelState.IsValid)
            {
                return ValidationProblem(
                    ModelState);
            }

            try
            {
                var usuario =
                    await _service.ActualizarAsync(
                        id,
                        dto,
                        User.IsInRole(
                            "Administrador"));

                // 200 OK con los datos actualizados.
                return Ok(usuario);
            }
            catch (KeyNotFoundException ex)
            {
                // El usuario con ese id no existe en Identity.
                return NotFound(
                    new
                    {
                        mensaje = ex.Message
                    });
            }
            catch (UnauthorizedAccessException ex)
            {
                // Empleado intentó escalar privilegios → 403.
                return StatusCode(
                    StatusCodes.Status403Forbidden,
                    new
                    {
                        mensaje = ex.Message
                    });
            }
            catch (InvalidOperationException ex)
            {
                // Violación de reglas de Identity o de negocio.
                return BadRequest(
                    new
                    {
                        mensaje = ex.Message
                    });
            }
        }

        // --------------------------------------------------------
        // DELETE api/usuarios/{id}
        // --------------------------------------------------------
        // BAJA LÓGICA del usuario (no eliminación física).
        // El usuario queda inactivo: no puede hacer login ni operar
        // en el sistema, pero sus datos históricos se conservan.
        //
        // Se envía el idSolicitante para que el servicio impida
        // que un usuario se dé de baja a sí mismo, y para que un
        // Empleado no pueda dar de baja a un Administrador.
        // Devuelve 204 No Content (sin body) al tener éxito.
        [HttpDelete("{id}")]
        public async Task<IActionResult>
            DarDeBaja(
                string id)
        {
            try
            {
                // Obtenemos el ID del usuario que hace la solicitud
                // para pasárselo al servicio junto con el flag de Admin.
                var idSolicitante =
                    User.FindFirstValue(
                        ClaimTypes.NameIdentifier);

                if (string.IsNullOrWhiteSpace(
                        idSolicitante))
                {
                    return Unauthorized(
                        new
                        {
                            mensaje =
                                "No se pudo identificar " +
                                "al usuario autenticado."
                        });
                }

                // El servicio valida que no se dé de baja a sí mismo
                // y que un Empleado no pueda dar de baja a un Administrador.
                await _service.DarDeBajaAsync(
                    id,
                    idSolicitante,
                    User.IsInRole(
                        "Administrador"));

                // 204 No Content: la baja se realizó, no hay body que devolver.
                return NoContent();
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(
                    new
                    {
                        mensaje = ex.Message
                    });
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(
                    StatusCodes.Status403Forbidden,
                    new
                    {
                        mensaje = ex.Message
                    });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(
                    new
                    {
                        mensaje = ex.Message
                    });
            }
        }

        // --------------------------------------------------------
        // PUT api/usuarios/{id}/reactivar
        // --------------------------------------------------------
        // Reactiva un usuario previamente dado de baja (baja lógica).
        // Solo disponible para Administrador y Empleado (heredado de clase).
        // Un Empleado tampoco puede reactivar a un Administrador dado de baja
        // (el servicio lo controla con el flag esAdministrador).
        [HttpPut("{id}/reactivar")]
        public async Task<
            ActionResult<UsuarioDetalleDto>>
            Reactivar(
                string id)
        {
            try
            {
                // Se pasa el flag esAdministrador para que el servicio
                // controle si el Empleado tiene permiso para reactivar
                // al usuario objetivo.
                var usuario =
                    await _service.ReactivarAsync(
                        id,
                        User.IsInRole(
                            "Administrador"));

                // 200 OK con los datos del usuario reactivado.
                return Ok(usuario);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(
                    new
                    {
                        mensaje = ex.Message
                    });
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(
                    StatusCodes.Status403Forbidden,
                    new
                    {
                        mensaje = ex.Message
                    });
            }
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
