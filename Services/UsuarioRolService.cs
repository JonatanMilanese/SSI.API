/*
 * ============================================================
 * UsuarioRolService.cs - Servicio de cambio de rol de usuario
 * ============================================================
 *
 * ¿Qué hace este servicio?
 * Implementa el cambio de rol de un usuario, operación exclusiva del Administrador.
 *
 * ¿Por qué es una operación sensible?
 * El rol de un usuario define TODO lo que puede ver y hacer en el sistema.
 * Cambiar un rol implica:
 *   - Quitar todos los roles actuales del usuario en Identity.
 *   - Asignar el nuevo rol.
 *   - Actualizar las vinculaciones (IdAfiliado, IdPrestador) según el nuevo rol.
 *   - Actualizar el SecurityStamp para invalidar el JWT actual del usuario.
 *     Al expirar su token, el usuario deberá hacer login nuevamente y recibirá
 *     un nuevo token con el rol actualizado.
 *
 * Restricciones:
 *   - Solo el Administrador puede cambiar roles (el controller lo verifica con [Authorize]).
 *   - Un Administrador no puede cambiar su propio rol.
 *   - El nuevo rol debe ser uno de los roles permitidos del sistema.
 *   - Si el nuevo rol es Afiliado o Prestador, se debe proveer la vinculación correspondiente.
 *   - Si el nuevo rol es Administrador, Empleado o Auditor, no puede tener vinculaciones.
 *
 * Transaccionalidad:
 *   Todas las operaciones de Identity dentro de CambiarRolAsync se envuelven en una
 *   transacción de base de datos. Si cualquier paso falla, se hace ROLLBACK para
 *   dejar la BD en el estado original (sin roles a medias ni datos inconsistentes).
 * ============================================================
 */

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SSI.API.Data;
using SSI.API.DTOs.Usuarios;
using SSI.API.Interfaces;
using SSI.API.Models;

namespace SSI.API.Services
{
    public class UsuarioRolService
        : IUsuarioRolService
    {
        // Lista de todos los roles válidos del sistema.
        // Se usa para validar el rol recibido en el DTO antes de asignarlo.
        private static readonly string[] RolesPermitidos =
        {
            "Administrador",
            "Empleado",
            "Auditor",
            "Afiliado",
            "Prestador"
        };

        // UserManager de Identity: provee los métodos para quitar y asignar roles,
        // actualizar el usuario y el SecurityStamp.
        private readonly UserManager<ApplicationUser>
            _userManager;

        // RoleManager de Identity: permite verificar que el rol exista en AspNetRoles.
        private readonly RoleManager<IdentityRole>
            _roleManager;

        // Repositorio de usuarios: para recargar el usuario con las propiedades
        // de navegación (Afiliado, Prestador) después de la operación.
        private readonly IUsuarioRepository
            _usuarioRepository;

        // Contexto de EF Core: para validar la existencia y estado del afiliado/prestador
        // y para gestionar la transacción de base de datos.
        private readonly SsiContext
            _context;

        public UsuarioRolService(
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            IUsuarioRepository usuarioRepository,
            SsiContext context)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _usuarioRepository = usuarioRepository;
            _context = context;
        }

        /*
         * CambiarRolAsync: cambia el rol de un usuario, incluyendo sus vinculaciones.
         *
         * Flujo detallado:
         *   1. Valida parámetros de entrada (IDs, que no sea el propio admin).
         *   2. Busca el usuario en Identity.
         *   3. Normaliza y valida el nuevo rol.
         *   4. Valida las vinculaciones requeridas por el nuevo rol.
         *   5. Inicia una transacción de BD.
         *   6. Quita todos los roles actuales del usuario.
         *   7. Aplica las nuevas vinculaciones (IdAfiliado / IdPrestador) en el objeto usuario.
         *   8. Actualiza el usuario en Identity (guarda vinculaciones).
         *   9. Asigna el nuevo rol en Identity.
         *  10. Actualiza el SecurityStamp (invalida el JWT actual del usuario).
         *  11. Hace COMMIT si todo salió bien, ROLLBACK si algo falló.
         *  12. Recarga y devuelve el DTO de detalle actualizado.
         *
         * Parámetros:
         *   - idUsuario:                  ID del usuario al que se le cambia el rol.
         *   - dto:                        contiene el nuevo rol y las vinculaciones opcionales.
         *   - idAdministradorSolicitante: ID del Administrador que hace el cambio.
         */
        public async Task<UsuarioDetalleDto>
            CambiarRolAsync(
                string idUsuario,
                UsuarioCambiarRolDto dto,
                string idAdministradorSolicitante)
        {
            if (string.IsNullOrWhiteSpace(idUsuario))
            {
                throw new InvalidOperationException(
                    "El identificador del usuario no es válido.");
            }

            if (string.IsNullOrWhiteSpace(
                    idAdministradorSolicitante))
            {
                throw new UnauthorizedAccessException(
                    "No se pudo identificar al Administrador.");
            }

            // Un Administrador no puede cambiar su propio rol.
            // Si quisiera hacerlo, quedaría sin acceso a funciones de administración.
            if (idUsuario ==
                idAdministradorSolicitante)
            {
                throw new InvalidOperationException(
                    "No puede cambiar su propio rol.");
            }

            // Busca el usuario destino en Identity.
            var usuario =
                await _userManager.FindByIdAsync(
                    idUsuario);

            if (usuario is null)
            {
                throw new KeyNotFoundException(
                    "No se encontró el usuario.");
            }

            // Normaliza el texto del rol para que "AUDITOR", "auditor" y "Auditor" sean equivalentes.
            dto.Rol = NormalizarRol(dto.Rol);

            // Verifica que el rol sea uno de los permitidos y que exista en Identity.
            await ValidarRolAsync(dto.Rol);

            // Valida las vinculaciones requeridas según el nuevo rol:
            //   - Afiliado: requiere IdAfiliado válido, activo y sin otro usuario.
            //   - Prestador: requiere IdPrestador válido, activo y sin otro usuario.
            //   - Otros roles: no deben tener vinculaciones.
            await ValidarVinculacionAsync(
                usuario,
                dto);

            // ── Transacción de base de datos ──────────────────────────────────
            // Se usa una transacción explícita porque el cambio de rol involucra
            // múltiples operaciones en Identity (quitar roles, actualizar usuario,
            // agregar rol, actualizar stamp) que deben ejecutarse de forma atómica.
            await using var transaccion =
                await _context.Database
                    .BeginTransactionAsync();

            try
            {
                // Obtiene todos los roles actuales del usuario para quitarlos.
                var rolesActuales =
                    await _userManager
                        .GetRolesAsync(usuario);

                // Quita todos los roles actuales. En este sistema siempre hay uno,
                // pero el método acepta una lista para mayor robustez.
                if (rolesActuales.Count > 0)
                {
                    var resultadoQuitarRoles =
                        await _userManager
                            .RemoveFromRolesAsync(
                                usuario,
                                rolesActuales);

                    if (!resultadoQuitarRoles.Succeeded)
                    {
                        throw new InvalidOperationException(
                            ConstruirMensajeIdentity(
                                resultadoQuitarRoles));
                    }
                }

                // Actualiza las propiedades IdAfiliado e IdPrestador del usuario
                // según el nuevo rol (solo se aplica en memoria, aún no se guarda).
                AplicarVinculacion(
                    usuario,
                    dto);

                // Persiste los cambios en el objeto usuario (vinculaciones) en AspNetUsers.
                var resultadoActualizarUsuario =
                    await _userManager
                        .UpdateAsync(usuario);

                if (!resultadoActualizarUsuario.Succeeded)
                {
                    throw new InvalidOperationException(
                        ConstruirMensajeIdentity(
                            resultadoActualizarUsuario));
                }

                // Agrega el nuevo rol al usuario en la tabla AspNetUserRoles de Identity.
                var resultadoAgregarRol =
                    await _userManager
                        .AddToRoleAsync(
                            usuario,
                            dto.Rol);

                if (!resultadoAgregarRol.Succeeded)
                {
                    throw new InvalidOperationException(
                        ConstruirMensajeIdentity(
                            resultadoAgregarRol));
                }

                // Actualiza el SecurityStamp: cambia el GUID de seguridad almacenado en el usuario.
                // Esto invalida el token JWT actual del usuario (cuando vuelva a loguearse
                // recibirá un nuevo token con el rol actualizado).
                // Es una medida de seguridad crítica: sin esto, el usuario podría seguir usando
                // su token con el rol anterior hasta que expire naturalmente.
                var resultadoStamp =
                    await _userManager
                        .UpdateSecurityStampAsync(
                            usuario);

                if (!resultadoStamp.Succeeded)
                {
                    throw new InvalidOperationException(
                        ConstruirMensajeIdentity(
                            resultadoStamp));
                }

                // Si todas las operaciones fueron exitosas, confirma la transacción.
                // Todos los cambios se guardan en la BD de forma permanente.
                await transaccion.CommitAsync();
            }
            catch
            {
                // Si cualquier operación falló, se revierte TODO lo que se hizo en la transacción.
                // El usuario mantiene su rol original y la BD queda en estado consistente.
                await transaccion.RollbackAsync();

                throw;
            }

            // Recarga el usuario desde el repositorio para incluir las propiedades
            // de navegación (Afiliado, Prestador) y devolver el DTO completo.
            var usuarioActualizado =
                await _usuarioRepository
                    .ObtenerPorIdAsync(
                        usuario.Id);

            if (usuarioActualizado is null)
            {
                throw new InvalidOperationException(
                    "El rol fue actualizado, pero no pudo " +
                    "recuperarse la información del usuario.");
            }

            // Obtiene los roles actualizados para incluirlos en el DTO de respuesta.
            var rolesActualizados =
                await _userManager
                    .GetRolesAsync(
                        usuarioActualizado);

            return MapearDetalle(
                usuarioActualizado,
                rolesActualizados);
        }

        /*
         * ValidarRolAsync: verifica que el rol sea uno de los permitidos
         * Y que exista en la tabla AspNetRoles de Identity.
         *
         * La doble verificación es importante:
         *   - La lista local (RolesPermitidos) garantiza que solo se usen los roles del sistema.
         *   - RoleExistsAsync garantiza que el rol esté correctamente inicializado en la BD.
         */
        private async Task ValidarRolAsync(
            string rol)
        {
            if (!RolesPermitidos.Contains(
                    rol,
                    StringComparer.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "El rol indicado no es válido.");
            }

            if (!await _roleManager
                    .RoleExistsAsync(rol))
            {
                throw new InvalidOperationException(
                    $"El rol {rol} no existe en Identity.");
            }
        }

        /*
         * ValidarVinculacionAsync: aplica las reglas de vinculación según el nuevo rol.
         *
         * Reglas:
         *   - Afiliado: debe informar un IdAfiliado válido, activo y sin usuario vinculado.
         *     Limpia IdPrestador para no dejar datos inconsistentes.
         *   - Prestador: debe informar un IdPrestador válido, activo y sin usuario vinculado.
         *     Limpia IdAfiliado.
         *   - Administrador/Empleado/Auditor: NO pueden tener ninguna vinculación.
         *     Si se envían IdAfiliado o IdPrestador, se rechaza la operación.
         */
        private async Task ValidarVinculacionAsync(
            ApplicationUser usuario,
            UsuarioCambiarRolDto dto)
        {
            switch (dto.Rol)
            {
                case "Afiliado":
                    await ValidarAfiliadoAsync(
                        usuario,
                        dto.IdAfiliado);

                    // El nuevo rol es Afiliado, por lo que no debe tener IdPrestador.
                    dto.IdPrestador = null;
                    break;

                case "Prestador":
                    await ValidarPrestadorAsync(
                        usuario,
                        dto.IdPrestador);

                    // El nuevo rol es Prestador, por lo que no debe tener IdAfiliado.
                    dto.IdAfiliado = null;
                    break;

                case "Administrador":
                case "Empleado":
                case "Auditor":
                    if (dto.IdAfiliado.HasValue ||
                        dto.IdPrestador.HasValue)
                    {
                        throw new InvalidOperationException(
                            $"Un usuario con rol {dto.Rol} no debe " +
                            "vincularse con un afiliado ni con " +
                            "un prestador.");
                    }

                    // Limpia ambas vinculaciones para usuarios sin entidad asociada.
                    dto.IdAfiliado = null;
                    dto.IdPrestador = null;
                    break;

                default:
                    throw new InvalidOperationException(
                        "El rol indicado no es válido.");
            }
        }

        /*
         * ValidarAfiliadoAsync: verifica que el afiliado sea válido para la vinculación.
         *
         * Verifica:
         *   1. Que se haya informado un ID de afiliado válido (positivo).
         *   2. Que el afiliado exista en la BD.
         *   3. Que el afiliado esté activo.
         *   4. Que el afiliado no esté vinculado a otro usuario diferente (relación 1 a 1).
         *      El propio usuario se excluye de la verificación por si ya tenía este afiliado.
         */
        private async Task ValidarAfiliadoAsync(
            ApplicationUser usuario,
            int? idAfiliado)
        {
            if (!idAfiliado.HasValue ||
                idAfiliado.Value <= 0)
            {
                throw new InvalidOperationException(
                    "Debe seleccionar un afiliado.");
            }

            // AsNoTracking: consulta de solo lectura, sin cargar el objeto en el contexto EF.
            var afiliado =
                await _context.Afiliados
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        x =>
                            x.IdAfiliado ==
                            idAfiliado.Value);

            if (afiliado is null)
            {
                throw new InvalidOperationException(
                    "No se encontró el afiliado seleccionado.");
            }

            if (!afiliado.EsActivo)
            {
                throw new InvalidOperationException(
                    "El afiliado seleccionado está inactivo.");
            }

            // Verifica que el afiliado no esté vinculado a OTRO usuario (excluye al propio).
            var vinculadoAotroUsuario =
                await _context.Users
                    .AsNoTracking()
                    .AnyAsync(
                        x =>
                            x.IdAfiliado ==
                                idAfiliado.Value &&
                            x.Id != usuario.Id);

            if (vinculadoAotroUsuario)
            {
                throw new InvalidOperationException(
                    "El afiliado seleccionado ya tiene " +
                    "otro usuario asociado.");
            }
        }

        /*
         * ValidarPrestadorAsync: igual que ValidarAfiliadoAsync pero para Prestador.
         * Verifica existencia, estado activo y que no haya otro usuario vinculado.
         */
        private async Task ValidarPrestadorAsync(
            ApplicationUser usuario,
            int? idPrestador)
        {
            if (!idPrestador.HasValue ||
                idPrestador.Value <= 0)
            {
                throw new InvalidOperationException(
                    "Debe seleccionar un prestador.");
            }

            var prestador =
                await _context.Prestadores
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        x =>
                            x.IdPrestador ==
                            idPrestador.Value);

            if (prestador is null)
            {
                throw new InvalidOperationException(
                    "No se encontró el prestador seleccionado.");
            }

            if (!prestador.EsActivo)
            {
                throw new InvalidOperationException(
                    "El prestador seleccionado está inactivo.");
            }

            var vinculadoAotroUsuario =
                await _context.Users
                    .AsNoTracking()
                    .AnyAsync(
                        x =>
                            x.IdPrestador ==
                                idPrestador.Value &&
                            x.Id != usuario.Id);

            if (vinculadoAotroUsuario)
            {
                throw new InvalidOperationException(
                    "El prestador seleccionado ya tiene " +
                    "otro usuario asociado.");
            }
        }

        /*
         * AplicarVinculacion: actualiza las propiedades IdAfiliado e IdPrestador
         * en el objeto ApplicationUser según el nuevo rol.
         *
         * Reglas:
         *   - Afiliado: se asigna IdAfiliado y se borra IdPrestador.
         *   - Prestador: se asigna IdPrestador y se borra IdAfiliado.
         *   - Otros roles: se borran ambas vinculaciones.
         *
         * Este método solo modifica el objeto en memoria. La persistencia se hace
         * después con _userManager.UpdateAsync(usuario) dentro de la transacción.
         */
        private static void AplicarVinculacion(
            ApplicationUser usuario,
            UsuarioCambiarRolDto dto)
        {
            switch (dto.Rol)
            {
                case "Afiliado":
                    usuario.IdAfiliado =
                        dto.IdAfiliado;

                    // El usuario ya no puede ser Prestador, se limpia la vinculación anterior.
                    usuario.IdPrestador =
                        null;
                    break;

                case "Prestador":
                    usuario.IdPrestador =
                        dto.IdPrestador;

                    // El usuario ya no puede ser Afiliado, se limpia la vinculación anterior.
                    usuario.IdAfiliado =
                        null;
                    break;

                default:
                    // Para Administrador, Empleado o Auditor: sin vinculaciones.
                    usuario.IdAfiliado =
                        null;

                    usuario.IdPrestador =
                        null;
                    break;
            }
        }

        /*
         * NormalizarRol: busca el nombre oficial del rol ignorando mayúsculas/minúsculas.
         * Permite que "AUDITOR", "auditor" y "Auditor" sean reconocidos como "Auditor".
         * Si el rol no está en la lista, devuelve el texto tal como llegó (para que
         * la validación posterior lo rechace con un mensaje claro).
         */
        private static string NormalizarRol(
            string rol)
        {
            if (string.IsNullOrWhiteSpace(rol))
            {
                return string.Empty;
            }

            // Busca el nombre oficial en la lista con comparación case-insensitive.
            var rolNormalizado =
                RolesPermitidos.FirstOrDefault(
                    x => x.Equals(
                        rol.Trim(),
                        StringComparison.OrdinalIgnoreCase));

            // Devuelve el nombre oficial o el texto original limpio si no se encontró.
            return rolNormalizado
                ?? rol.Trim();
        }

        /*
         * ConstruirMensajeIdentity: convierte la lista de errores de Identity
         * en un único mensaje concatenado y sin duplicados.
         * A diferencia de UsuarioService, aquí se usa la descripción original sin traducir.
         */
        private static string ConstruirMensajeIdentity(
            IdentityResult resultado)
        {
            var errores =
                resultado.Errors
                    .Select(
                        x => x.Description)
                    .Distinct();

            return string.Join(
                " ",
                errores);
        }

        /*
         * MapearDetalle: convierte un ApplicationUser al DTO completo de detalle.
         * Incluye todos los campos del usuario, sus roles y las vinculaciones.
         * Este mismo DTO se usa en UsuarioService y UsuarioRolService para uniformidad.
         */
        private static UsuarioDetalleDto MapearDetalle(
            ApplicationUser usuario,
            IList<string> roles)
        {
            return new UsuarioDetalleDto
            {
                // ID único del usuario (GUID como string, clave primaria de Identity).
                Id =
                    usuario.Id,

                UserName =
                    usuario.UserName
                    ?? string.Empty,

                Email =
                    usuario.Email
                    ?? string.Empty,

                PhoneNumber =
                    usuario.PhoneNumber,

                Nombre =
                    usuario.Nombre,

                Apellido =
                    usuario.Apellido,

                // Formato "Apellido, Nombre" para ordenamiento y visualización uniforme.
                NombreCompleto =
                    $"{usuario.Apellido}, " +
                    $"{usuario.Nombre}",

                // Lista de roles del usuario (refleja el nuevo rol tras el cambio).
                Roles =
                    roles.ToList(),

                IdAfiliado =
                    usuario.IdAfiliado,

                NumeroAfiliado =
                    usuario.Afiliado?
                        .NumeroAfiliado,

                NombreAfiliado =
                    usuario.Afiliado is null
                        ? null
                        : $"{usuario.Afiliado.Apellido}, " +
                          $"{usuario.Afiliado.Nombre}",

                IdPrestador =
                    usuario.IdPrestador,

                CodigoPrestador =
                    usuario.Prestador?
                        .Codigo,

                NombrePrestador =
                    usuario.Prestador?
                        .Nombre,

                EmailConfirmado =
                    usuario.EmailConfirmed,

                TelefonoConfirmado =
                    usuario.PhoneNumberConfirmed,

                // Indica si el usuario tiene 2FA habilitado.
                DosFactoresHabilitado =
                    usuario.TwoFactorEnabled,

                // Si está habilitado, Identity puede bloquear la cuenta por intentos fallidos.
                BloqueoHabilitado =
                    usuario.LockoutEnabled,

                // Fecha hasta la que está bloqueada la cuenta (null si no hay bloqueo activo).
                FechaFinBloqueo =
                    usuario.LockoutEnd,

                EsActivo =
                    usuario.EsActivo,

                FechaAlta =
                    usuario.FechaAlta,

                FechaBaja =
                    usuario.FechaBaja
            };
        }
    }
}
