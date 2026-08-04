/*
 * ============================================================
 * UsuarioService.cs - Servicio ABM de Usuarios
 * ============================================================
 *
 * ¿Qué hace este servicio?
 * Implementa el ABM (Alta, Baja, Modificación) completo de usuarios
 * del sistema. Se apoya en ASP.NET Core Identity para todas las
 * operaciones que involucran contraseñas, roles y seguridad.
 *
 * ¿Qué es ASP.NET Core Identity?
 * Es el framework de gestión de usuarios de ASP.NET. Provee:
 *   - UserManager<TUser>: operaciones CRUD sobre usuarios, contraseñas y roles.
 *   - RoleManager<TRole>: gestión de los roles disponibles en el sistema.
 *   - Hashing automático de contraseñas (nunca se guarda texto plano).
 *   - Bloqueo de cuentas por intentos fallidos.
 *   - Validaciones configurables de contraseña.
 *
 * Diferencia entre baja lógica y baja en Identity:
 *   - En este sistema NO se elimina al usuario de la BD (baja física).
 *   - Se usa baja LÓGICA: se marca EsActivo=false y se registra FechaBaja.
 *   - Identity sigue teniendo el usuario; el login se rechaza en AuthService
 *     al verificar EsActivo antes de validar la contraseña.
 *   - Esto preserva la trazabilidad: las autorizaciones y acciones del usuario
 *     quedan vinculadas aunque la cuenta esté dada de baja.
 *
 * Roles del sistema:
 *   Administrador, Empleado, Auditor, Afiliado, Prestador.
 *
 * Permisos de gestión:
 *   - Administrador: puede gestionar TODOS los usuarios.
 *   - Empleado: solo puede gestionar usuarios con rol Afiliado o Prestador.
 * ============================================================
 */

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SSI.API.Data;
using SSI.API.DTOs.Common;
using SSI.API.DTOs.Usuarios;
using SSI.API.Interfaces;
using SSI.API.Models;

namespace SSI.API.Services
{
    public class UsuarioService : IUsuarioService
    {
        // Lista de todos los roles válidos del sistema.
        // Se usa para validar que el rol enviado en el DTO sea uno de estos.
        private static readonly string[] RolesPermitidos =
        {
            "Administrador",
            "Empleado",
            "Auditor",
            "Afiliado",
            "Prestador"
        };

        // _repository: consultas propias del sistema (paginación, joins con Afiliado/Prestador).
        private readonly IUsuarioRepository _repository;

        // _userManager: operaciones de Identity (crear usuario, asignar rol, actualizar, etc.).
        private readonly UserManager<ApplicationUser> _userManager;

        // _roleManager: verifica que un rol exista en las tablas de Identity antes de asignarlo.
        private readonly RoleManager<IdentityRole> _roleManager;

        // _context: acceso directo a EF Core para validaciones de Afiliado y Prestador.
        private readonly SsiContext _context;

        public UsuarioService(
            IUsuarioRepository repository,
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            SsiContext context)
        {
            _repository = repository;
            _userManager = userManager;
            _roleManager = roleManager;
            _context = context;
        }

        // ============================================================
        // LISTADO PAGINADO
        // ============================================================

        /*
         * ObtenerPaginadoAsync: devuelve una página de usuarios con filtros opcionales.
         *
         * La paginación es fundamental en sistemas con muchos registros para no
         * traer toda la tabla de una vez. Se calcula:
         *   totalPaginas = ceil(totalRegistros / tamanioPagina)
         *
         * Parámetros:
         *   - pagina:           número de página (mínimo 1).
         *   - tamanioPagina:    registros por página (entre 1 y 100).
         *   - buscar:           texto para filtrar por nombre, apellido o email.
         *   - rol:              filtra por rol específico (ej. "Auditor").
         *   - incluirInactivos: si true, incluye usuarios dados de baja.
         */
        public async Task<PagedResponseDto<UsuarioDto>>
            ObtenerPaginadoAsync(
                int pagina,
                int tamanioPagina,
                string? buscar,
                string? rol,
                bool incluirInactivos)
        {
            // Saneamiento de parámetros: valores fuera de rango se corrigen silenciosamente.
            pagina = pagina < 1
                ? 1
                : pagina;

            tamanioPagina = tamanioPagina switch
            {
                < 1 => 10,
                > 100 => 100,
                _ => tamanioPagina
            };

            // El repositorio devuelve los usuarios paginados junto con el total de registros.
            var resultado =
                await _repository.ObtenerPaginadoAsync(
                    pagina,
                    tamanioPagina,
                    buscar,
                    rol,
                    incluirInactivos);

            var items = new List<UsuarioDto>();

            // Para cada usuario se consultan sus roles en Identity y se mapea al DTO de listado.
            // GetRolesAsync hace una consulta adicional a AspNetUserRoles por cada usuario.
            foreach (var usuario in resultado.Items)
            {
                var roles =
                    await _userManager.GetRolesAsync(usuario);

                items.Add(
                    MapearListado(
                        usuario,
                        roles));
            }

            // Calcula el total de páginas. Si no hay registros, totalPaginas = 0.
            var totalPaginas =
                resultado.TotalRegistros == 0
                    ? 0
                    : (int)Math.Ceiling(
                        resultado.TotalRegistros /
                        (double)tamanioPagina);

            return new PagedResponseDto<UsuarioDto>
            {
                Items = items,
                PaginaActual = pagina,
                TamanioPagina = tamanioPagina,
                TotalRegistros = resultado.TotalRegistros,
                TotalPaginas = totalPaginas
            };
        }

        // ============================================================
        // DETALLE
        // ============================================================

        /*
         * ObtenerPorIdAsync: devuelve el detalle completo de un usuario por su ID.
         * Devuelve null si el ID es inválido o el usuario no existe.
         * El DTO de detalle incluye más campos que el de listado (teléfono, bloqueo, etc.).
         */
        public async Task<UsuarioDetalleDto?>
            ObtenerPorIdAsync(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return null;
            }

            var usuario =
                await _repository.ObtenerPorIdAsync(id);

            if (usuario is null)
            {
                return null;
            }

            // Obtiene los roles del usuario para incluirlos en el DTO de detalle.
            var roles =
                await _userManager.GetRolesAsync(usuario);

            return MapearDetalle(
                usuario,
                roles);
        }

        // ============================================================
        // CREACIÓN
        // ============================================================

        /*
         * CrearAsync: crea un nuevo usuario en Identity con su rol y vinculaciones.
         *
         * Flujo:
         *   1. Normaliza los datos del DTO (trim, lowercase).
         *   2. Valida que el rol sea permitido y que el solicitante tenga permiso para asignarlo.
         *   3. Verifica que el username y el email no estén ya en uso.
         *   4. Valida las vinculaciones según el rol (Afiliado → IdAfiliado, Prestador → IdPrestador).
         *   5. Crea el usuario con Identity (incluye hashing de contraseña).
         *   6. Asigna el rol al usuario.
         *   7. Recupera y devuelve el usuario creado como DTO de detalle.
         *
         * Si la asignación de rol falla, se hace rollback eliminando el usuario recién creado
         * para no dejar usuarios huérfanos sin rol en la base de datos.
         *
         * El parámetro solicitanteEsAdministrador determina qué roles puede crear el que llama:
         *   - true (Administrador): puede crear cualquier rol.
         *   - false (Empleado): solo puede crear Afiliado o Prestador.
         */
        public async Task<UsuarioDetalleDto>
            CrearAsync(
                UsuarioCreateDto dto,
                bool solicitanteEsAdministrador)
        {
            // Normaliza campos del DTO antes de cualquier validación.
            NormalizarDtoCreacion(dto);

            // Valida que el rol sea uno de los permitidos y que el solicitante tenga permiso.
            await ValidarRolAsync(
                dto.Rol,
                solicitanteEsAdministrador);

            // Verifica unicidad de username y email en las tablas de Identity.
            await ValidarUsuarioYCorreoCreacionAsync(dto);

            // Valida y ajusta las vinculaciones según el rol (afiliado/prestador).
            await ValidarVinculacionesCreacionAsync(dto);

            // Construye el objeto ApplicationUser con todos los datos del DTO.
            var usuario = new ApplicationUser
            {
                UserName = dto.UserName,
                Email = dto.Email,
                PhoneNumber =
                    LimpiarTexto(dto.PhoneNumber),

                Nombre = dto.Nombre,
                Apellido = dto.Apellido,

                // Vinculaciones opcionales: solo se asignan si el rol lo requiere.
                IdAfiliado = dto.IdAfiliado,
                IdPrestador = dto.IdPrestador,

                // Si el email fue confirmado externamente (ej. por un admin), se marca true.
                EmailConfirmed = dto.EmailConfirmado,
                PhoneNumberConfirmed = false,

                EsActivo = dto.EsActivo,
                // FechaAlta siempre se registra. FechaBaja solo si se crea como inactivo.
                FechaAlta = DateTime.UtcNow,
                FechaBaja = dto.EsActivo
                    ? null
                    : DateTime.UtcNow,

                // Habilita el mecanismo de bloqueo de cuenta de Identity.
                LockoutEnabled = true
            };

            // Identity crea el usuario en AspNetUsers y hashea la contraseña automáticamente.
            var resultadoCreacion =
                await _userManager.CreateAsync(
                    usuario,
                    dto.Password);

            if (!resultadoCreacion.Succeeded)
            {
                // Construye un mensaje de error legible a partir de los errores de Identity.
                throw new InvalidOperationException(
                    ConstruirMensajeIdentity(
                        resultadoCreacion));
            }

            // Asigna el rol al usuario en la tabla AspNetUserRoles de Identity.
            var resultadoRol =
                await _userManager.AddToRoleAsync(
                    usuario,
                    dto.Rol);

            if (!resultadoRol.Succeeded)
            {
                // Si no se pudo asignar el rol, se elimina el usuario recién creado
                // para no dejar la BD en un estado inconsistente (usuario sin rol).
                await _userManager.DeleteAsync(usuario);

                throw new InvalidOperationException(
                    ConstruirMensajeIdentity(
                        resultadoRol));
            }

            // Recarga el usuario desde la BD mediante el repositorio para incluir
            // las propiedades de navegación (Afiliado, Prestador) en el DTO.
            var usuarioCreado =
                await _repository.ObtenerPorIdAsync(
                    usuario.Id);

            if (usuarioCreado is null)
            {
                throw new InvalidOperationException(
                    "El usuario fue creado, pero no pudo " +
                    "recuperarse su información.");
            }

            var roles =
                await _userManager.GetRolesAsync(
                    usuarioCreado);

            return MapearDetalle(
                usuarioCreado,
                roles);
        }

        // ============================================================
        // ACTUALIZACIÓN
        // ============================================================

        /*
         * ActualizarAsync: modifica los datos de un usuario existente.
         *
         * NO modifica la contraseña ni el rol (esas operaciones tienen sus propios servicios:
         * UsuarioPasswordService y UsuarioRolService).
         *
         * Sí puede modificar:
         *   - Username, email, teléfono, nombre, apellido.
         *   - Confirmación de email.
         *   - Vinculación con afiliado o prestador (según el rol actual).
         *
         * Las vinculaciones (IdAfiliado/IdPrestador) solo se actualizan según el rol ACTUAL
         * del usuario; no se puede cambiar el rol desde aquí.
         */
        public async Task<UsuarioDetalleDto>
            ActualizarAsync(
                string id,
                UsuarioUpdateDto dto,
                bool solicitanteEsAdministrador)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new InvalidOperationException(
                    "El identificador del usuario no es válido.");
            }

            // FindByIdAsync busca directamente en Identity (AspNetUsers).
            var usuario =
                await _userManager.FindByIdAsync(id);

            if (usuario is null)
            {
                throw new KeyNotFoundException(
                    "No se encontró el usuario.");
            }

            // Obtiene el rol actual para verificar si el Empleado tiene permiso de modificarlo.
            var roles =
                await _userManager.GetRolesAsync(usuario);

            // Un Empleado no puede modificar a un Administrador, otro Empleado o un Auditor.
            ValidarPermisoSobreUsuario(
                roles,
                solicitanteEsAdministrador);

            NormalizarDtoActualizacion(dto);

            // Verifica que el nuevo username/email no colisionen con otro usuario existente.
            await ValidarUsuarioYCorreoActualizacionAsync(
                usuario,
                dto);

            // Valida las nuevas vinculaciones según el rol actual del usuario.
            await ValidarVinculacionesActualizacionAsync(
                usuario,
                roles,
                dto);

            // Actualiza los campos del objeto usuario en memoria (aún no se guarda en BD).
            usuario.UserName = dto.UserName;
            usuario.Email = dto.Email;
            usuario.PhoneNumber =
                LimpiarTexto(dto.PhoneNumber);

            usuario.Nombre = dto.Nombre;
            usuario.Apellido = dto.Apellido;

            usuario.EmailConfirmed =
                dto.EmailConfirmado;

            // Actualiza las vinculaciones según el rol actual del usuario.
            // Un Afiliado solo tiene IdAfiliado; un Prestador solo tiene IdPrestador;
            // otros roles (Administrador, Empleado, Auditor) no tienen ninguna vinculación.
            var rolActual =
                roles.FirstOrDefault();

            switch (rolActual)
            {
                case "Afiliado":
                    usuario.IdAfiliado =
                        dto.IdAfiliado;

                    usuario.IdPrestador =
                        null;
                    break;

                case "Prestador":
                    usuario.IdPrestador =
                        dto.IdPrestador;

                    usuario.IdAfiliado =
                        null;
                    break;

                default:
                    usuario.IdAfiliado =
                        null;

                    usuario.IdPrestador =
                        null;
                    break;
            }

            // Persiste los cambios en la tabla AspNetUsers a través de Identity.
            var resultado =
                await _userManager.UpdateAsync(usuario);

            if (!resultado.Succeeded)
            {
                throw new InvalidOperationException(
                    ConstruirMensajeIdentity(resultado));
            }

            // Recarga desde el repositorio para incluir las propiedades de navegación.
            var usuarioActualizado =
                await _repository.ObtenerPorIdAsync(id);

            if (usuarioActualizado is null)
            {
                throw new InvalidOperationException(
                    "El usuario fue actualizado, pero no pudo " +
                    "recuperarse su información.");
            }

            var rolesActualizados =
                await _userManager.GetRolesAsync(
                    usuarioActualizado);

            return MapearDetalle(
                usuarioActualizado,
                rolesActualizados);
        }

        // ============================================================
        // BAJA LÓGICA
        // ============================================================

        /*
         * DarDeBajaAsync: realiza la baja LÓGICA de un usuario (no lo elimina de la BD).
         *
         * Baja lógica vs baja física:
         *   - Baja FÍSICA: DELETE en la BD. Se pierde el registro y toda referencia.
         *   - Baja LÓGICA: se marca EsActivo=false y FechaBaja=ahora. El usuario sigue
         *     existiendo en la BD pero no puede iniciar sesión.
         *
         * Ventajas de la baja lógica:
         *   - Trazabilidad: las autorizaciones del usuario siguen vinculadas a su cuenta.
         *   - Recuperable: se puede reactivar el usuario más adelante.
         *   - Auditoría: queda registro de cuándo fue dado de baja.
         *
         * Restricciones:
         *   - No puede darse de baja a sí mismo.
         *   - Un Empleado no puede dar de baja a un Administrador, Empleado o Auditor.
         *   - No se puede dar de baja a un usuario ya inactivo.
         *
         * Además de marcar EsActivo=false, se actualiza el SecurityStamp de Identity.
         * El SecurityStamp es un valor que cambia cuando hay eventos de seguridad
         * (cambio de contraseña, baja, etc.). Aunque el login principal se bloquea
         * por EsActivo en AuthService, este mecanismo añade una capa adicional.
         */
        public async Task DarDeBajaAsync(
            string id,
            string idUsuarioSolicitante,
            bool solicitanteEsAdministrador)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new InvalidOperationException(
                    "El identificador del usuario no es válido.");
            }

            // Un usuario no puede darse de baja a sí mismo.
            if (id == idUsuarioSolicitante)
            {
                throw new InvalidOperationException(
                    "No puede dar de baja su propio usuario.");
            }

            var usuario =
                await _userManager.FindByIdAsync(id);

            if (usuario is null)
            {
                throw new KeyNotFoundException(
                    "No se encontró el usuario.");
            }

            var roles =
                await _userManager.GetRolesAsync(usuario);

            // Verifica que quien hace la solicitud tenga permiso sobre este usuario.
            ValidarPermisoSobreUsuario(
                roles,
                solicitanteEsAdministrador);

            // No tiene sentido dar de baja a alguien que ya está inactivo.
            if (!usuario.EsActivo)
            {
                throw new InvalidOperationException(
                    "El usuario ya se encuentra inactivo.");
            }

            // Aplica la baja lógica: marca como inactivo y registra la fecha.
            usuario.EsActivo = false;
            usuario.FechaBaja = DateTime.UtcNow;

            /*
             * Cambia el sello de seguridad de Identity.
             * La validación principal de acceso sigue siendo EsActivo
             * dentro de AuthService.
             */
            var resultadoStamp =
                await _userManager.UpdateSecurityStampAsync(
                    usuario);

            if (!resultadoStamp.Succeeded)
            {
                throw new InvalidOperationException(
                    ConstruirMensajeIdentity(
                        resultadoStamp));
            }

            // Persiste los cambios (EsActivo=false, FechaBaja) en la BD.
            var resultado =
                await _userManager.UpdateAsync(usuario);

            if (!resultado.Succeeded)
            {
                throw new InvalidOperationException(
                    ConstruirMensajeIdentity(resultado));
            }
        }

        // ============================================================
        // REACTIVACIÓN
        // ============================================================

        /*
         * ReactivarAsync: revierte la baja lógica de un usuario, poniéndolo activo nuevamente.
         *
         * Antes de reactivar, verifica que las vinculaciones del usuario sigan siendo válidas:
         *   - Si es Afiliado: su afiliado vinculado debe existir y estar activo.
         *   - Si es Prestador: su prestador vinculado debe existir y estar activo.
         * No tiene sentido reactivar un usuario cuya entidad vinculada está inactiva.
         *
         * Al reactivar: EsActivo=true, FechaBaja=null.
         */
        public async Task<UsuarioDetalleDto>
            ReactivarAsync(
                string id,
                bool solicitanteEsAdministrador)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new InvalidOperationException(
                    "El identificador del usuario no es válido.");
            }

            var usuario =
                await _userManager.FindByIdAsync(id);

            if (usuario is null)
            {
                throw new KeyNotFoundException(
                    "No se encontró el usuario.");
            }

            var roles =
                await _userManager.GetRolesAsync(usuario);

            ValidarPermisoSobreUsuario(
                roles,
                solicitanteEsAdministrador);

            // No se puede reactivar a alguien que ya está activo.
            if (usuario.EsActivo)
            {
                throw new InvalidOperationException(
                    "El usuario ya se encuentra activo.");
            }

            // Verifica que la entidad vinculada (afiliado/prestador) siga activa.
            await ValidarVinculacionParaReactivarAsync(
                usuario,
                roles);

            // Revierte la baja lógica.
            usuario.EsActivo = true;
            usuario.FechaBaja = null;

            var resultado =
                await _userManager.UpdateAsync(usuario);

            if (!resultado.Succeeded)
            {
                throw new InvalidOperationException(
                    ConstruirMensajeIdentity(resultado));
            }

            // Recarga con propiedades de navegación para el DTO de respuesta.
            var usuarioActualizado =
                await _repository.ObtenerPorIdAsync(id);

            if (usuarioActualizado is null)
            {
                throw new InvalidOperationException(
                    "El usuario fue reactivado, pero no pudo " +
                    "recuperarse su información.");
            }

            var rolesActualizados =
                await _userManager.GetRolesAsync(
                    usuarioActualizado);

            return MapearDetalle(
                usuarioActualizado,
                rolesActualizados);
        }

        // ============================================================
        // VALIDACIONES DE CREACIÓN
        // ============================================================

        /*
         * ValidarRolAsync: verifica que el rol sea válido y que el solicitante
         * tenga permiso para asignarlo.
         *
         * Además consulta Identity para confirmar que el rol exista en la tabla AspNetRoles.
         * Esto evita errores si el sistema no fue inicializado correctamente (sin seed de roles).
         */
        private async Task ValidarRolAsync(
            string rol,
            bool solicitanteEsAdministrador)
        {
            // Busca el rol en la lista permitida usando comparación sin distinción de mayúsculas.
            var rolOficial =
                RolesPermitidos.FirstOrDefault(
                    x => x.Equals(
                        rol,
                        StringComparison.OrdinalIgnoreCase));

            if (rolOficial is null)
            {
                throw new InvalidOperationException(
                    "El rol indicado no es válido.");
            }

            // Verifica que el rol exista físicamente en la tabla AspNetRoles de Identity.
            if (!await _roleManager
                    .RoleExistsAsync(rolOficial))
            {
                throw new InvalidOperationException(
                    $"El rol {rolOficial} no existe en Identity.");
            }

            // Un Empleado solo puede crear usuarios con rol Afiliado o Prestador.
            // No puede crear Administradores, otros Empleados ni Auditores.
            if (!solicitanteEsAdministrador &&
                rolOficial is not
                    ("Afiliado" or "Prestador"))
            {
                throw new UnauthorizedAccessException(
                    "El Empleado solamente puede crear cuentas " +
                    "de Afiliado o Prestador.");
            }
        }

        /*
         * ValidarUsuarioYCorreoCreacionAsync: verifica que el username y el email
         * no estén ya en uso por otro usuario.
         * En Identity, tanto el username como el email deben ser únicos.
         */
        private async Task
            ValidarUsuarioYCorreoCreacionAsync(
                UsuarioCreateDto dto)
        {
            var usuarioExistente =
                await _userManager.FindByNameAsync(
                    dto.UserName);

            if (usuarioExistente is not null)
            {
                throw new InvalidOperationException(
                    "Ya existe un usuario con ese nombre de usuario.");
            }

            var correoExistente =
                await _userManager.FindByEmailAsync(
                    dto.Email);

            if (correoExistente is not null)
            {
                throw new InvalidOperationException(
                    "Ya existe un usuario con ese correo electrónico.");
            }
        }

        /*
         * ValidarVinculacionesCreacionAsync: aplica las reglas de negocio sobre
         * las vinculaciones del usuario según su rol:
         *   - Afiliado: debe vincular con un afiliado activo y sin usuario previo.
         *   - Prestador: debe vincular con un prestador activo y sin usuario previo.
         *   - Otros roles: NO deben tener vinculación (IdAfiliado e IdPrestador deben ser null).
         */
        private async Task
            ValidarVinculacionesCreacionAsync(
                UsuarioCreateDto dto)
        {
            switch (dto.Rol)
            {
                case "Afiliado":
                    await ValidarAfiliadoCreacionAsync(dto);
                    // Limpia IdPrestador por si el cliente lo envió por error.
                    dto.IdPrestador = null;
                    break;

                case "Prestador":
                    await ValidarPrestadorCreacionAsync(dto);
                    // Limpia IdAfiliado por si el cliente lo envió por error.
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
                            "vincularse con un afiliado ni con un prestador.");
                    }

                    dto.IdAfiliado = null;
                    dto.IdPrestador = null;
                    break;

                default:
                    throw new InvalidOperationException(
                        "El rol indicado no es válido.");
            }
        }

        /*
         * ValidarAfiliadoCreacionAsync: verifica que el afiliado exista, esté activo
         * y no tenga ya un usuario asociado (relación 1 a 1 entre Afiliado y Usuario).
         */
        private async Task ValidarAfiliadoCreacionAsync(
            UsuarioCreateDto dto)
        {
            if (!dto.IdAfiliado.HasValue ||
                dto.IdAfiliado.Value <= 0)
            {
                throw new InvalidOperationException(
                    "Debe seleccionar un afiliado para el usuario.");
            }

            // Consulta el afiliado sin tracking (AsNoTracking) porque es solo lectura.
            var afiliado =
                await _context.Afiliados
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        x => x.IdAfiliado ==
                             dto.IdAfiliado.Value);

            if (afiliado is null)
            {
                throw new InvalidOperationException(
                    "No se encontró el afiliado seleccionado.");
            }

            if (!afiliado.EsActivo)
            {
                throw new InvalidOperationException(
                    "El afiliado seleccionado se encuentra inactivo.");
            }

            // Verifica que ningún otro usuario esté ya vinculado a este afiliado.
            // Un afiliado no puede tener más de un usuario en el sistema.
            var yaVinculado =
                await _context.Users
                    .AsNoTracking()
                    .AnyAsync(
                        x => x.IdAfiliado ==
                             dto.IdAfiliado.Value);

            if (yaVinculado)
            {
                throw new InvalidOperationException(
                    "El afiliado seleccionado ya tiene " +
                    "un usuario asociado.");
            }
        }

        /*
         * ValidarPrestadorCreacionAsync: verifica que el prestador exista, esté activo
         * y no tenga ya un usuario asociado (relación 1 a 1 entre Prestador y Usuario).
         */
        private async Task ValidarPrestadorCreacionAsync(
            UsuarioCreateDto dto)
        {
            if (!dto.IdPrestador.HasValue ||
                dto.IdPrestador.Value <= 0)
            {
                throw new InvalidOperationException(
                    "Debe seleccionar un prestador para el usuario.");
            }

            var prestador =
                await _context.Prestadores
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        x => x.IdPrestador ==
                             dto.IdPrestador.Value);

            if (prestador is null)
            {
                throw new InvalidOperationException(
                    "No se encontró el prestador seleccionado.");
            }

            if (!prestador.EsActivo)
            {
                throw new InvalidOperationException(
                    "El prestador seleccionado se encuentra inactivo.");
            }

            var yaVinculado =
                await _context.Users
                    .AsNoTracking()
                    .AnyAsync(
                        x => x.IdPrestador ==
                             dto.IdPrestador.Value);

            if (yaVinculado)
            {
                throw new InvalidOperationException(
                    "El prestador seleccionado ya tiene " +
                    "un usuario asociado.");
            }
        }

        // ============================================================
        // VALIDACIONES DE ACTUALIZACIÓN
        // ============================================================

        /*
         * ValidarPermisoSobreUsuario: verifica que quien solicita la operación
         * tenga permisos para actuar sobre el usuario destino.
         *
         * Un Empleado (no Administrador) solo puede gestionar usuarios con rol
         * Afiliado o Prestador. No puede tocar a otros Empleados, Auditores ni Admins.
         */
        private static void ValidarPermisoSobreUsuario(
            IList<string> rolesUsuario,
            bool solicitanteEsAdministrador)
        {
            // El Administrador tiene acceso irrestricto sobre todos los usuarios.
            if (solicitanteEsAdministrador)
            {
                return;
            }

            // Si el solicitante es Empleado, verifica que el usuario destino sea Afiliado o Prestador.
            var rol =
                rolesUsuario.FirstOrDefault();

            if (rol is not ("Afiliado" or "Prestador"))
            {
                throw new UnauthorizedAccessException(
                    "El Empleado solamente puede administrar " +
                    "usuarios con rol Afiliado o Prestador.");
            }
        }

        /*
         * ValidarUsuarioYCorreoActualizacionAsync: igual que en creación, pero permite
         * que el usuario conserve su propio username/email (compara IDs para excluirlo).
         */
        private async Task
            ValidarUsuarioYCorreoActualizacionAsync(
                ApplicationUser usuario,
                UsuarioUpdateDto dto)
        {
            var usuarioConMismoNombre =
                await _userManager.FindByNameAsync(
                    dto.UserName);

            // Permite que el usuario mantenga su propio username (mismo ID = mismo usuario).
            if (usuarioConMismoNombre is not null &&
                usuarioConMismoNombre.Id != usuario.Id)
            {
                throw new InvalidOperationException(
                    "Ya existe otro usuario con ese nombre de usuario.");
            }

            var usuarioConMismoCorreo =
                await _userManager.FindByEmailAsync(
                    dto.Email);

            // Igual para el email: permite mantener el mismo email.
            if (usuarioConMismoCorreo is not null &&
                usuarioConMismoCorreo.Id != usuario.Id)
            {
                throw new InvalidOperationException(
                    "Ya existe otro usuario con ese correo electrónico.");
            }
        }

        /*
         * ValidarVinculacionesActualizacionAsync: valida las vinculaciones al actualizar.
         * La diferencia con la creación es que aquí se usa el rol ACTUAL del usuario
         * (no se puede cambiar el rol desde este método).
         */
        private async Task
            ValidarVinculacionesActualizacionAsync(
                ApplicationUser usuario,
                IList<string> roles,
                UsuarioUpdateDto dto)
        {
            var rol =
                roles.FirstOrDefault();

            switch (rol)
            {
                case "Afiliado":
                    await ValidarAfiliadoActualizacionAsync(
                        usuario,
                        dto);

                    dto.IdPrestador = null;
                    break;

                case "Prestador":
                    await ValidarPrestadorActualizacionAsync(
                        usuario,
                        dto);

                    dto.IdAfiliado = null;
                    break;

                default:
                    if (dto.IdAfiliado.HasValue ||
                        dto.IdPrestador.HasValue)
                    {
                        throw new InvalidOperationException(
                            $"Un usuario con rol {rol} no debe " +
                            "vincularse con un afiliado ni con un prestador.");
                    }

                    dto.IdAfiliado = null;
                    dto.IdPrestador = null;
                    break;
            }
        }

        /*
         * ValidarAfiliadoActualizacionAsync: valida el afiliado al actualizar.
         * Permite mantener el mismo afiliado (excluye al propio usuario de la verificación de unicidad).
         */
        private async Task
            ValidarAfiliadoActualizacionAsync(
                ApplicationUser usuario,
                UsuarioUpdateDto dto)
        {
            if (!dto.IdAfiliado.HasValue ||
                dto.IdAfiliado.Value <= 0)
            {
                throw new InvalidOperationException(
                    "Debe seleccionar un afiliado.");
            }

            var afiliado =
                await _context.Afiliados
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        x => x.IdAfiliado ==
                             dto.IdAfiliado.Value);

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
            var afiliadoYaVinculado =
                await _context.Users
                    .AsNoTracking()
                    .AnyAsync(
                        x =>
                            x.IdAfiliado ==
                                dto.IdAfiliado.Value &&
                            x.Id != usuario.Id);

            if (afiliadoYaVinculado)
            {
                throw new InvalidOperationException(
                    "El afiliado seleccionado ya tiene " +
                    "otro usuario asociado.");
            }
        }

        /*
         * ValidarPrestadorActualizacionAsync: igual que el de afiliado pero para Prestador.
         */
        private async Task
            ValidarPrestadorActualizacionAsync(
                ApplicationUser usuario,
                UsuarioUpdateDto dto)
        {
            if (!dto.IdPrestador.HasValue ||
                dto.IdPrestador.Value <= 0)
            {
                throw new InvalidOperationException(
                    "Debe seleccionar un prestador.");
            }

            var prestador =
                await _context.Prestadores
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        x => x.IdPrestador ==
                             dto.IdPrestador.Value);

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

            var prestadorYaVinculado =
                await _context.Users
                    .AsNoTracking()
                    .AnyAsync(
                        x =>
                            x.IdPrestador ==
                                dto.IdPrestador.Value &&
                            x.Id != usuario.Id);

            if (prestadorYaVinculado)
            {
                throw new InvalidOperationException(
                    "El prestador seleccionado ya tiene " +
                    "otro usuario asociado.");
            }
        }

        // ============================================================
        // VALIDACIÓN PARA REACTIVAR
        // ============================================================

        /*
         * ValidarVinculacionParaReactivarAsync: antes de reactivar un usuario,
         * verifica que su entidad vinculada (afiliado o prestador) siga activa.
         *
         * Caso de uso: se dio de baja al afiliado y luego al usuario. Si el afiliado
         * sigue inactivo, no tiene sentido reactivar al usuario Afiliado.
         */
        private async Task
            ValidarVinculacionParaReactivarAsync(
                ApplicationUser usuario,
                IList<string> roles)
        {
            var rol =
                roles.FirstOrDefault();

            if (rol == "Afiliado")
            {
                if (!usuario.IdAfiliado.HasValue)
                {
                    throw new InvalidOperationException(
                        "El usuario no tiene un afiliado vinculado.");
                }

                // Verifica que el afiliado exista y esté activo en la BD.
                var afiliadoActivo =
                    await _context.Afiliados
                        .AsNoTracking()
                        .AnyAsync(
                            x =>
                                x.IdAfiliado ==
                                    usuario.IdAfiliado.Value &&
                                x.EsActivo);

                if (!afiliadoActivo)
                {
                    throw new InvalidOperationException(
                        "No se puede reactivar el usuario porque " +
                        "su afiliado se encuentra inactivo.");
                }
            }

            if (rol == "Prestador")
            {
                if (!usuario.IdPrestador.HasValue)
                {
                    throw new InvalidOperationException(
                        "El usuario no tiene un prestador vinculado.");
                }

                // Verifica que el prestador exista y esté activo en la BD.
                var prestadorActivo =
                    await _context.Prestadores
                        .AsNoTracking()
                        .AnyAsync(
                            x =>
                                x.IdPrestador ==
                                    usuario.IdPrestador.Value &&
                                x.EsActivo);

                if (!prestadorActivo)
                {
                    throw new InvalidOperationException(
                        "No se puede reactivar el usuario porque " +
                        "su prestador se encuentra inactivo.");
                }
            }
        }

        // ============================================================
        // NORMALIZACIÓN
        // ============================================================

        /*
         * NormalizarDtoCreacion: limpia y estandariza los campos del DTO antes de usarlos.
         * - Username y email se convierten a minúsculas para evitar duplicados por capitalización.
         * - Se eliminan espacios en blanco al inicio y final de cada campo.
         * - El rol se normaliza para que "AUDITOR", "auditor" y "Auditor" sean equivalentes.
         */
        private static void NormalizarDtoCreacion(
            UsuarioCreateDto dto)
        {
            dto.UserName =
                dto.UserName
                    .Trim()
                    .ToLowerInvariant();

            dto.Email =
                dto.Email
                    .Trim()
                    .ToLowerInvariant();

            dto.Nombre =
                dto.Nombre.Trim();

            dto.Apellido =
                dto.Apellido.Trim();

            dto.PhoneNumber =
                LimpiarTexto(dto.PhoneNumber);

            // Normaliza el rol: busca el nombre oficial y lo reemplaza para tener mayúsculas correctas.
            dto.Rol =
                RolesPermitidos.FirstOrDefault(
                    x => x.Equals(
                        dto.Rol.Trim(),
                        StringComparison.OrdinalIgnoreCase))
                ?? dto.Rol.Trim();
        }

        /*
         * NormalizarDtoActualizacion: igual que el de creación pero para el DTO de actualización.
         * No normaliza el rol porque la actualización no cambia el rol del usuario.
         */
        private static void NormalizarDtoActualizacion(
            UsuarioUpdateDto dto)
        {
            dto.UserName =
                dto.UserName
                    .Trim()
                    .ToLowerInvariant();

            dto.Email =
                dto.Email
                    .Trim()
                    .ToLowerInvariant();

            dto.Nombre =
                dto.Nombre.Trim();

            dto.Apellido =
                dto.Apellido.Trim();

            dto.PhoneNumber =
                LimpiarTexto(dto.PhoneNumber);
        }

        /*
         * LimpiarTexto: elimina espacios en blanco y retorna null si el texto queda vacío.
         * Se usa para campos opcionales como teléfono, donde vacío equivale a null.
         */
        private static string? LimpiarTexto(
            string? texto)
        {
            return string.IsNullOrWhiteSpace(texto)
                ? null
                : texto.Trim();
        }

        // ============================================================
        // ERRORES DE IDENTITY
        // ============================================================

        /*
         * ConstruirMensajeIdentity: convierte la lista de errores de Identity
         * en un único string legible para el usuario final.
         * Traduce los códigos de error técnicos al español.
         */
        private static string ConstruirMensajeIdentity(
            IdentityResult resultado)
        {
            var errores =
                resultado.Errors
                    .Select(
                        x => TraducirErrorIdentity(
                            x.Code,
                            x.Description))
                    .Distinct();

            return string.Join(
                " ",
                errores);
        }

        /*
         * TraducirErrorIdentity: mapea los códigos de error estándar de Identity
         * a mensajes en español comprensibles para el usuario final.
         * Los códigos son constantes string definidas por el framework de Identity.
         */
        private static string TraducirErrorIdentity(
            string codigo,
            string descripcion)
        {
            return codigo switch
            {
                "DuplicateUserName" =>
                    "El nombre de usuario ya existe.",

                "DuplicateEmail" =>
                    "El correo electrónico ya existe.",

                "InvalidUserName" =>
                    "El nombre de usuario contiene " +
                    "caracteres no permitidos.",

                "InvalidEmail" =>
                    "El correo electrónico no es válido.",

                "PasswordTooShort" =>
                    "La contraseña es demasiado corta.",

                "PasswordRequiresDigit" =>
                    "La contraseña debe contener " +
                    "al menos un número.",

                "PasswordRequiresLower" =>
                    "La contraseña debe contener " +
                    "al menos una letra minúscula.",

                "PasswordRequiresUpper" =>
                    "La contraseña debe contener " +
                    "al menos una letra mayúscula.",

                "PasswordRequiresNonAlphanumeric" =>
                    "La contraseña debe contener " +
                    "al menos un símbolo.",

                // Para cualquier otro código no contemplado, se usa la descripción original de Identity.
                _ => descripcion
            };
        }

        // ============================================================
        // MAPEOS
        // ============================================================

        /*
         * MapearListado: convierte un ApplicationUser al DTO simplificado para listas.
         * Incluye los campos esenciales para mostrar en una grilla/tabla de usuarios.
         * No incluye campos sensibles ni de seguridad (bloqueo, 2FA, etc.).
         */
        private static UsuarioDto MapearListado(
            ApplicationUser usuario,
            IList<string> roles)
        {
            return new UsuarioDto
            {
                Id = usuario.Id,

                UserName =
                    usuario.UserName
                    ?? string.Empty,

                Email =
                    usuario.Email
                    ?? string.Empty,

                Nombre = usuario.Nombre,
                Apellido = usuario.Apellido,

                // Formato "Apellido, Nombre" para ordenamiento alfabético en la UI.
                NombreCompleto =
                    $"{usuario.Apellido}, {usuario.Nombre}",

                // Un usuario solo tiene un rol; si no tiene ninguno se muestra "Sin rol".
                Rol =
                    roles.FirstOrDefault()
                    ?? "Sin rol",

                // Datos de la vinculación con Afiliado (null si el rol no es Afiliado).
                IdAfiliado = usuario.IdAfiliado,

                NumeroAfiliado =
                    usuario.Afiliado?
                        .NumeroAfiliado,

                NombreAfiliado =
                    usuario.Afiliado is null
                        ? null
                        : $"{usuario.Afiliado.Apellido}, " +
                          $"{usuario.Afiliado.Nombre}",

                // Datos de la vinculación con Prestador (null si el rol no es Prestador).
                IdPrestador = usuario.IdPrestador,

                CodigoPrestador =
                    usuario.Prestador?
                        .Codigo,

                NombrePrestador =
                    usuario.Prestador?
                        .Nombre,

                EmailConfirmado =
                    usuario.EmailConfirmed,

                EsActivo = usuario.EsActivo,
                FechaAlta = usuario.FechaAlta,
                FechaBaja = usuario.FechaBaja
            };
        }

        /*
         * MapearDetalle: convierte un ApplicationUser al DTO completo de detalle.
         * Incluye campos adicionales de seguridad de Identity: 2FA, bloqueo, confirmaciones.
         * Se usa en los endpoints de creación, actualización y consulta individual.
         */
        private static UsuarioDetalleDto MapearDetalle(
            ApplicationUser usuario,
            IList<string> roles)
        {
            return new UsuarioDetalleDto
            {
                Id = usuario.Id,

                UserName =
                    usuario.UserName
                    ?? string.Empty,

                Email =
                    usuario.Email
                    ?? string.Empty,

                PhoneNumber =
                    usuario.PhoneNumber,

                Nombre = usuario.Nombre,
                Apellido = usuario.Apellido,

                NombreCompleto =
                    $"{usuario.Apellido}, {usuario.Nombre}",

                // Lista de roles (en este sistema siempre tiene uno, pero el DTO admite varios).
                Roles = roles.ToList(),

                IdAfiliado = usuario.IdAfiliado,

                NumeroAfiliado =
                    usuario.Afiliado?
                        .NumeroAfiliado,

                NombreAfiliado =
                    usuario.Afiliado is null
                        ? null
                        : $"{usuario.Afiliado.Apellido}, " +
                          $"{usuario.Afiliado.Nombre}",

                IdPrestador = usuario.IdPrestador,

                CodigoPrestador =
                    usuario.Prestador?
                        .Codigo,

                NombrePrestador =
                    usuario.Prestador?
                        .Nombre,

                // Indica si el usuario verificó su email (haciendo clic en un enlace de confirmación).
                EmailConfirmado =
                    usuario.EmailConfirmed,

                // Indica si el usuario verificó su número de teléfono.
                TelefonoConfirmado =
                    usuario.PhoneNumberConfirmed,

                // Indica si el usuario tiene habilitada la autenticación de dos factores (2FA).
                DosFactoresHabilitado =
                    usuario.TwoFactorEnabled,

                // Si el bloqueo está habilitado, Identity puede bloquear la cuenta
                // automáticamente tras varios intentos fallidos de login.
                BloqueoHabilitado =
                    usuario.LockoutEnabled,

                // Fecha hasta la que la cuenta está bloqueada (null si no está bloqueada).
                FechaFinBloqueo =
                    usuario.LockoutEnd,

                EsActivo = usuario.EsActivo,
                FechaAlta = usuario.FechaAlta,
                FechaBaja = usuario.FechaBaja
            };
        }
    }
}
