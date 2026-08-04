/*
 * ============================================================
 * AuthService.cs - Servicio de autenticación
 * ============================================================
 *
 * ¿Qué hace este servicio?
 * AuthService es el punto de entrada del proceso de login.
 * Su responsabilidad es:
 *   1. Validar que el usuario exista (por nombre de usuario o email).
 *   2. Verificar que la cuenta esté activa (no dada de baja).
 *   3. Comprobar que la contraseña sea correcta usando ASP.NET Identity.
 *   4. Obtener los roles asignados al usuario.
 *   5. Delegar a JwtService la generación del token JWT.
 *   6. Devolver un LoginResponseDto con todos los datos de sesión.
 *
 * Patrón utilizado: Servicio de aplicación (Application Service).
 * Este servicio orquesta operaciones del repositorio y otros servicios,
 * pero no accede directamente a la base de datos (eso lo hace el repositorio).
 *
 * Devuelve null en lugar de lanzar excepciones para no revelar
 * si el usuario existe o no (buena práctica de seguridad).
 * ============================================================
 */

using SSI.API.DTOs.Auth;
using SSI.API.Interfaces;

namespace SSI.API.Services
{
    public class AuthService : IAuthService
    {
        // _authRepository: acceso a datos de autenticación (buscar usuario, verificar password, obtener roles).
        private readonly IAuthRepository _authRepository;

        // _jwtService: responsable de construir y firmar el token JWT.
        private readonly IJwtService _jwtService;

        public AuthService(
            IAuthRepository authRepository,
            IJwtService jwtService)
        {
            _authRepository = authRepository;
            _jwtService = jwtService;
        }

        /*
         * LoginAsync: ejecuta el flujo completo de autenticación.
         * Recibe un LoginRequestDto con el nombre de usuario (o email) y la contraseña.
         * Devuelve un LoginResponseDto con el token y los datos de sesión,
         * o null si las credenciales son inválidas (sin revelar el motivo exacto).
         */
        public async Task<LoginResponseDto?> LoginAsync(
            LoginRequestDto request)
        {
            // ── Paso 1: Normalizar el input ───────────────────────────────────
            // Se eliminan espacios en blanco al inicio y al final del campo usuario
            // para evitar errores por espacios accidentales al tipear.
            var usuarioBuscado =
                request.Usuario.Trim();

            // ── Paso 2: Buscar el usuario en la base de datos ─────────────────
            // El repositorio busca por nombre de usuario O por correo electrónico,
            // permitiendo que el usuario pueda loguearse con cualquiera de los dos.
            var user =
                await _authRepository
                    .BuscarPorUsuarioOCorreoAsync(
                        usuarioBuscado);

            // Si no existe ningún usuario con ese nombre o email, se rechaza el login.
            // No se indica si el usuario "no existe" para no facilitar enumeración de usuarios.
            if (user is null)
            {
                return null;
            }

             // Una cuenta dada de baja no puede iniciar sesión,
             // aunque la contraseña sea correcta.
            if (!user.EsActivo)
            {
                return null;
            }

            // ── Paso 3: Verificar la contraseña ──────────────────────────────
            // ASP.NET Identity aplica hashing (BCrypt/PBKDF2) a las contraseñas.
            // Nunca se guarda la contraseña en texto plano; Identity verifica
            // comparando el hash almacenado con el hash de la contraseña ingresada.
            var passwordValida =
                await _authRepository
                    .VerificarPasswordAsync(
                        user,
                        request.Password);

            // Si la contraseña no coincide, se rechaza el login silenciosamente.
            if (!passwordValida)
            {
                return null;
            }

            // ── Paso 4: Obtener los roles del usuario ─────────────────────────
            // Los roles determinan los permisos del usuario (Auditor, Prestador, etc.).
            // Se cargan desde la tabla AspNetUserRoles de Identity.
            var roles =
                await _authRepository
                    .ObtenerRolesAsync(user);

            // ── Paso 5: Generar el token JWT ──────────────────────────────────
            // Se delega la construcción del token a JwtService, que incluye
            // los claims del usuario (ID, nombre, email, roles, etc.) y lo firma.
            var tokenResult =
                await _jwtService
                    .GenerarTokenAsync(
                        user,
                        roles);

            // ── Paso 6: Construir y devolver la respuesta de login ────────────
            // LoginResponseDto es el objeto que se envía al cliente con todo
            // lo necesario para iniciar la sesión en el frontend:
            //   - Token JWT para autenticar futuros requests.
            //   - Expiration para que el cliente sepa cuándo renovar el token.
            //   - Datos del usuario (ID, nombre completo, roles, IDs de entidades vinculadas).
            return new LoginResponseDto
            {
                // El token JWT en formato string (header.payload.signature).
                Token =
                    tokenResult.Token,

                // Fecha y hora exacta en que el token expirará (en UTC).
                Expiration =
                    tokenResult.Expiration,

                // ID único del usuario en el sistema Identity (GUID como string).
                UserId =
                    user.Id,

                // Nombre de usuario (username) para mostrar en la UI.
                UserName =
                    user.UserName
                    ?? string.Empty,

                // Nombre y apellido concatenados para mostrar en la interfaz.
                NombreCompleto =
                    $"{user.Nombre} {user.Apellido}"
                        .Trim(),

                // Lista de roles del usuario. En este sistema cada usuario tiene uno solo,
                // pero se devuelve como lista para ser extensible.
                Roles =
                    roles,

                // ID del afiliado vinculado (solo si el usuario tiene rol Afiliado).
                // El frontend puede usar este dato para filtrar las prestaciones del afiliado.
                IdAfiliado =
                    user.IdAfiliado,

                // ID del prestador vinculado (solo si el usuario tiene rol Prestador).
                // El frontend lo usa para mostrar solo las autorizaciones del prestador.
                IdPrestador =
                    user.IdPrestador
            };
        }
    }
}
