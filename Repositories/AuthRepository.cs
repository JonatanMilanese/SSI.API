// =============================================================================
// AuthRepository.cs
// CAPA DE ACCESO A DATOS — Repositorio de Autenticación
// =============================================================================
// Maneja la verificación de identidad de los usuarios del sistema.
// NO usa EF Core directamente: delega en UserManager<ApplicationUser>,
// la clase de ASP.NET Core Identity que gestiona usuarios con seguridad
// incorporada (contraseñas hasheadas, lockout, etc.).
//
// ASP.NET Core Identity se encarga de:
//   - Almacenar contraseñas con hash + salt (bcrypt/PBKDF2).
//   - Gestionar roles y permisos.
//   - Bloquear cuentas por intentos fallidos (lockout).
//
// Este repositorio abstrae el acceso a Identity para que la capa de
// servicio no dependa directamente de UserManager (permite testear con mocks).
// =============================================================================

using Microsoft.AspNetCore.Identity;
using SSI.API.Interfaces;
using SSI.API.Models;

namespace SSI.API.Repositories
{
    public class AuthRepository : IAuthRepository
    {
        // UserManager es el servicio de Identity que maneja operaciones de usuario.
        // Inyectado por constructor → se configura automáticamente con DI.
        private readonly UserManager<ApplicationUser> _userManager;

        public AuthRepository(UserManager<ApplicationUser> userManager)
        {
            _userManager = userManager;
        }

        // =====================================================================
        // BuscarPorUsuarioOCorreoAsync
        // Permite al usuario hacer login con su nombre de usuario (UserName)
        // O con su dirección de correo electrónico (Email).
        //
        // Flujo:
        //   1. Intenta encontrar el usuario por UserName.
        //   2. Si no lo encuentra, intenta por Email.
        //   3. Si tampoco lo encuentra por email, retorna null.
        //
        // Esto mejora la UX: el usuario no necesita recordar si se registró
        // con su email o con un nombre de usuario.
        //
        // FindByNameAsync y FindByEmailAsync son métodos seguros de Identity
        // que hacen búsqueda case-insensitive y normalizan el input.
        // =====================================================================
        public async Task<ApplicationUser?> BuscarPorUsuarioOCorreoAsync(
            string usuario)
        {
            // Primer intento: búsqueda por nombre de usuario.
            var user = await _userManager.FindByNameAsync(usuario);

            if (user is not null)
            {
                // Encontrado por nombre de usuario → retorna inmediatamente.
                return user;
            }

            // Segundo intento: búsqueda por correo electrónico.
            return await _userManager.FindByEmailAsync(usuario);
        }

        // =====================================================================
        // VerificarPasswordAsync
        // Compara la contraseña ingresada con el hash almacenado en la BD.
        //
        // CheckPasswordAsync usa el algoritmo de hash configurado en Identity
        // (por defecto PBKDF2 con HMAC-SHA256) para verificar sin almacenar
        // la contraseña en texto plano en ningún momento.
        //
        // Retorna:
        //   - true → la contraseña es correcta
        //   - false → la contraseña no coincide (o la cuenta está bloqueada)
        //
        // NUNCA se almacena ni compara texto plano: siempre se trabaja con
        // el hash de la contraseña.
        // =====================================================================
        public async Task<bool> VerificarPasswordAsync(
            ApplicationUser user,
            string password)
        {
            return await _userManager.CheckPasswordAsync(user, password);
        }

        // =====================================================================
        // ObtenerRolesAsync
        // Retorna la lista de roles asignados al usuario.
        //
        // Los roles en este sistema pueden ser, por ejemplo:
        //   - "Admin": administrador del sistema
        //   - "Auditor": auditor médico que aprueba/rechaza autorizaciones
        //   - "Prestador": médico que solicita autorizaciones
        //   - "Afiliado": beneficiario que consulta sus autorizaciones
        //
        // Los roles se usan para:
        //   1. Incluirlos como "claims" en el JWT generado al login.
        //   2. Controlar el acceso a endpoints con [Authorize(Roles = "...")].
        //
        // GetRolesAsync consulta la tabla AspNetUserRoles (tabla pivote de Identity).
        // =====================================================================
        public async Task<IList<string>> ObtenerRolesAsync(
            ApplicationUser user)
        {
            return await _userManager.GetRolesAsync(user);
        }
    }
}
