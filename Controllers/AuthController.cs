// ============================================================
// AuthController - Autenticación y perfil de usuario
// ============================================================
// Este controller es el punto de entrada al sistema para
// cualquier usuario. Gestiona dos responsabilidades:
//   1. Login: recibe credenciales y devuelve un JWT firmado.
//   2. Perfil: expone los datos del usuario autenticado
//      leyendo directamente los claims del token en memoria,
//      sin realizar ninguna consulta adicional a la base de datos.
//
// IMPORTANTE: Es el ÚNICO controller donde existe un endpoint
// sin [Authorize]. El login lleva [AllowAnonymous] porque es
// justamente el que genera el token; todos los demás
// endpoints de la API exigen que el token ya esté presente.
// ============================================================

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SSI.API.DTOs.Auth;
using SSI.API.Interfaces;

namespace SSI.API.Controllers
{
    // [ApiController] activa validación automática de modelos (ModelState)
    // y convenciones de respuesta HTTP para APIs REST.
    // [Route("api/[controller]")] → la ruta base será "api/auth"
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        // Dependencia inyectada: servicio que encapsula la lógica
        // de autenticación (validación de credenciales, generación de JWT).
        // Se usa readonly para garantizar que no se reasigne en ningún método.
        private readonly IAuthService _authService;

        // Constructor: ASP.NET Core resuelve IAuthService desde el
        // contenedor de dependencias configurado en Program.cs.
        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        // --------------------------------------------------------
        // POST api/auth/login
        // --------------------------------------------------------
        // [AllowAnonymous] anula cualquier política de autorización
        // global, permitiendo que este endpoint sea accesible sin token.
        // Recibe usuario y contraseña en el body (LoginRequestDto),
        // delega la validación al servicio y, si las credenciales son
        // correctas, devuelve un JWT junto con datos básicos del usuario.
        // Si las credenciales son incorrectas el servicio devuelve null
        // y se responde con 401 Unauthorized.
        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<ActionResult<LoginResponseDto>> Login(
            [FromBody] LoginRequestDto request)
        {
            // ModelState.IsValid verifica las anotaciones de datos del DTO
            // (ej.: [Required], [MinLength]). Si alguna falla se devuelve
            // 422 Unprocessable Entity con los errores de validación.
            if (!ModelState.IsValid)
            {
                return ValidationProblem(ModelState);
            }

            // Delegamos la lógica al servicio: él consulta Identity,
            // valida la contraseña y construye el JWT si todo es correcto.
            var response = await _authService.LoginAsync(request);

            // Si el servicio devuelve null, las credenciales no son válidas.
            // Se responde 401 con un mensaje genérico para no dar pistas
            // sobre si el usuario existe o si es la contraseña la incorrecta.
            if (response is null)
            {
                return Unauthorized(new
                {
                    mensaje = "Usuario o contraseña incorrectos."
                });
            }

            // 200 OK con el DTO que contiene el token JWT y datos del usuario.
            return Ok(response);
        }

        // --------------------------------------------------------
        // GET api/auth/perfil
        // --------------------------------------------------------
        // [Authorize] sin roles específicos: cualquier usuario con
        // un JWT válido y no expirado puede acceder.
        // Este endpoint NO consulta la base de datos: lee directamente
        // los claims que ASP.NET Core extrajo del token al validarlo.
        // Es útil para que el frontend recargue los datos del usuario
        // sin necesitar un endpoint adicional de base de datos.
        [Authorize]
        [HttpGet("perfil")]
        public IActionResult Perfil()
        {
            return Ok(new
            {
                // User.FindFirst() busca el PRIMER claim que coincida con
                // el tipo indicado dentro del ClaimsPrincipal del request.
                // ClaimTypes.NameIdentifier corresponde al "sub" del JWT,
                // que almacena el ID único del usuario (GUID de Identity).
                userId = User.FindFirst(
                    System.Security.Claims.ClaimTypes.NameIdentifier)
                    ?.Value,

                // User.Identity.Name devuelve el claim de nombre de usuario
                // (generalmente el email o el userName de Identity).
                userName = User.Identity?.Name,

                // Claims personalizados que se añadieron al token en el
                // momento del login. No son claims estándar de OAuth/JWT,
                // sino propios del sistema SSI.
                nombre = User.FindFirst("nombre")?.Value,

                apellido = User.FindFirst("apellido")?.Value,

                // Estos claims permiten al frontend saber con qué entidad
                // está vinculado el usuario (para filtrar datos automáticamente).
                idAfiliado = User.FindFirst("idAfiliado")?.Value,

                idPrestador = User.FindFirst("idPrestador")?.Value,

                // User.FindAll() devuelve TODOS los claims del tipo Role,
                // ya que un usuario puede tener más de un rol asignado.
                // Se proyectan a una lista de strings para serialización JSON.
                roles = User.FindAll(
                    System.Security.Claims.ClaimTypes.Role)
                    .Select(c => c.Value)
                    .ToList()
            });
        }
    }
}
