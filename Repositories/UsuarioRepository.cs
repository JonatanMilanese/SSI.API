// =============================================================================
// UsuarioRepository.cs
// CAPA DE ACCESO A DATOS — Repositorio de Usuarios del Sistema
// =============================================================================
// Gestiona la consulta de usuarios del sistema (ApplicationUser extiende
// IdentityUser de ASP.NET Core Identity con campos propios del dominio).
//
// A diferencia de AuthRepository (que usa UserManager para autenticación),
// este repositorio usa el DbContext directamente para:
//   - Listar usuarios con paginación, búsqueda y filtro por rol.
//   - Obtener un usuario completo con sus entidades relacionadas
//     (afiliado o prestador vinculado).
//
// ApplicationUser puede estar asociado a:
//   - Un Afiliado (si el usuario es un beneficiario accediendo al sistema).
//   - Un Prestador (si el usuario es un médico/clínica).
//   - Ninguno (si es un auditor o administrador interno).
// =============================================================================

using Microsoft.EntityFrameworkCore;
using SSI.API.Data;
using SSI.API.Interfaces;
using SSI.API.Models;

namespace SSI.API.Repositories
{
    public class UsuarioRepository
        : IUsuarioRepository
    {
        // DbContext inyectado por constructor.
        private readonly SsiContext _context;

        public UsuarioRepository(
            SsiContext context)
        {
            _context = context;
        }

        // =====================================================================
        // ObtenerPaginadoAsync
        // Lista usuarios con múltiples criterios de búsqueda, filtro por rol
        // y paginación.
        //
        // Campos de búsqueda:
        //   - Campos propios del usuario: UserName, Email, Nombre, Apellido,
        //     PhoneNumber.
        //   - Campos del afiliado vinculado: NumeroAfiliado, Nombre, Apellido,
        //     NroDocumento.
        //   - Campos del prestador vinculado: Codigo, Nombre, Matricula, Cuit.
        //
        // Filtro por rol: usa un JOIN explícito con las tablas de Identity
        // (UserRoles y Roles) para filtrar solo los usuarios que tengan
        // el rol especificado. Esto es diferente a los filtros con Where()
        // simple porque involucra tablas intermedias de Identity.
        // =====================================================================
        public async Task<(
            List<ApplicationUser> Items,
            int TotalRegistros)>
            ObtenerPaginadoAsync(
                int pagina,
                int tamanioPagina,
                string? buscar,
                string? rol,
                bool incluirInactivos)
        {
            // La tabla de usuarios de Identity es _context.Users.
            // Se incluyen las entidades relacionadas para poder buscar
            // y mostrar datos del afiliado o prestador vinculado.
            var query =
                _context.Users
                    .AsNoTracking()
                    // Include: LEFT JOIN con la tabla Afiliados (puede ser null).
                    .Include(u => u.Afiliado)
                    // Include: LEFT JOIN con la tabla Prestadores (puede ser null).
                    .Include(u => u.Prestador)
                    .AsQueryable();

            // Filtra solo usuarios activos si no se piden inactivos.
            if (!incluirInactivos)
            {
                query = query.Where(
                    u => u.EsActivo);
            }

            // Búsqueda de texto libre en campos del usuario y sus entidades vinculadas.
            // Se verifica null antes de cada Contains() para campos nullable.
            if (!string.IsNullOrWhiteSpace(
                    buscar))
            {
                var texto =
                    buscar.Trim();

                query = query.Where(u =>
                    // Búsqueda en campos propios del usuario.
                    (u.UserName != null &&
                     u.UserName.Contains(texto)) ||

                    (u.Email != null &&
                     u.Email.Contains(texto)) ||

                    u.Nombre.Contains(texto) ||

                    u.Apellido.Contains(texto) ||

                    (u.PhoneNumber != null &&
                     u.PhoneNumber.Contains(texto)) ||

                    // Búsqueda en datos del afiliado vinculado (si tiene).
                    (u.Afiliado != null &&
                     (
                         u.Afiliado.NumeroAfiliado
                             .Contains(texto) ||

                         u.Afiliado.Nombre
                             .Contains(texto) ||

                         u.Afiliado.Apellido
                             .Contains(texto) ||

                         u.Afiliado.NroDocumento
                             .Contains(texto)
                     )) ||

                    // Búsqueda en datos del prestador vinculado (si tiene).
                    (u.Prestador != null &&
                     (
                         u.Prestador.Codigo
                             .Contains(texto) ||

                         u.Prestador.Nombre
                             .Contains(texto) ||

                         u.Prestador.Matricula
                             .Contains(texto) ||

                         u.Prestador.Cuit
                             .Contains(texto)
                     )));
            }

            // Filtro por rol: si se especifica un rol, se hace un JOIN explícito
            // con las tablas intermedias de Identity para filtrar los usuarios
            // que pertenecen a ese rol.
            // En SQL equivale a:
            //   INNER JOIN AspNetUserRoles ur ON u.Id = ur.UserId
            //   INNER JOIN AspNetRoles r ON ur.RoleId = r.Id
            //   WHERE r.Name = @rol
            if (!string.IsNullOrWhiteSpace(rol))
            {
                var rolNormalizado =
                    rol.Trim();

                // Sintaxis de consulta LINQ (query syntax) en lugar de fluent.
                // Más legible para expresar JOINs explícitos.
                query =
                    from usuario in query
                    join usuarioRol
                        in _context.UserRoles
                        on usuario.Id
                        equals usuarioRol.UserId
                    join identityRol
                        in _context.Roles
                        on usuarioRol.RoleId
                        equals identityRol.Id
                    where identityRol.Name ==
                          rolNormalizado
                    select usuario;
            }

            // Total antes de paginar.
            var totalRegistros =
                await query.CountAsync();

            // Orden alfabético y paginación.
            var items =
                await query
                    .OrderBy(u => u.Apellido)
                    .ThenBy(u => u.Nombre)
                    .ThenBy(u => u.UserName)
                    .Skip(
                        (pagina - 1) *
                        tamanioPagina)
                    .Take(tamanioPagina)
                    .ToListAsync();

            return (
                items,
                totalRegistros);
        }

        // =====================================================================
        // ObtenerPorIdAsync
        // Obtiene un usuario completo por su ID (string GUID de Identity).
        // Incluye el Afiliado y el Prestador vinculados para mostrar
        // la información completa del perfil del usuario.
        // AsNoTracking: solo lectura, sin rastreo de cambios.
        // =====================================================================
        public async Task<ApplicationUser?>
            ObtenerPorIdAsync(
                string id)
        {
            return await _context.Users
                .AsNoTracking()
                // Carga el afiliado asociado al usuario (si existe).
                .Include(u => u.Afiliado)
                // Carga el prestador asociado al usuario (si existe).
                .Include(u => u.Prestador)
                .FirstOrDefaultAsync(
                    u => u.Id == id);
        }
    }
}
