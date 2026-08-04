/*
 * ============================================================
 * JwtService.cs - Servicio de generación de tokens JWT
 * ============================================================
 *
 * ¿Qué es JWT (JSON Web Token)?
 * JWT es un estándar abierto (RFC 7519) para transmitir información
 * entre partes de forma segura como un objeto JSON. Se usa para
 * autenticación: el servidor genera un token al hacer login y el
 * cliente lo envía en cada solicitud posterior en el header
 * "Authorization: Bearer <token>".
 *
 * ¿Por qué se usa?
 * - Sin estado (stateless): el servidor no guarda sesiones; toda la
 *   información viaja dentro del propio token.
 * - Seguro: el token está firmado digitalmente, por lo que si alguien
 *   lo modifica, la firma deja de ser válida.
 * - Portable: puede usarse entre diferentes dominios y servicios.
 *
 * Estructura de un JWT:
 * Un token tiene tres partes separadas por puntos:
 *   header.payload.signature
 *
 *   - Header: algoritmo de firma y tipo de token (ej. HS256, JWT).
 *   - Payload: los "claims" (datos del usuario y metadatos).
 *   - Signature: firma HMAC del header + payload usando la clave secreta.
 *
 * Flujo simplificado:
 *   1. Usuario hace login con usuario y contraseña.
 *   2. El servidor genera un JWT con sus datos (claims) y lo firma.
 *   3. El cliente guarda el token y lo envía en cada request.
 *   4. El servidor verifica la firma y extrae los claims sin consultar la BD.
 * ============================================================
 */

using Microsoft.IdentityModel.Tokens;
using SSI.API.Interfaces;
using SSI.API.Models;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace SSI.API.Services
{
    public class JwtService : IJwtService
    {
        // IConfiguration permite leer valores de appsettings.json,
        // donde se guardan la clave secreta, el emisor y la audiencia del JWT.
        private readonly IConfiguration _configuration;

        public JwtService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        /*
         * GenerarTokenAsync: genera y devuelve el token JWT junto con su fecha de expiración.
         * Recibe el usuario autenticado y la lista de roles que tiene asignados.
         * Retorna una tupla: (string Token, DateTime Expiration).
         */
        public Task<(string Token, DateTime Expiration)> GenerarTokenAsync(
            ApplicationUser user,
            IList<string> roles)
        {
            // ── Lectura de configuración ──────────────────────────────────────
            // Estos valores se configuran en appsettings.json bajo la sección "Jwt".
            // Si alguno falta, se lanza una excepción para evitar tokens inseguros.

            // Clave secreta usada para firmar el token. Debe tener al menos 256 bits.
            var jwtKey = _configuration["Jwt:Key"]
                ?? throw new InvalidOperationException(
                    "No se encontró la configuración Jwt:Key.");

            // Issuer (emisor): identifica quién generó el token (normalmente la URL de la API).
            var jwtIssuer = _configuration["Jwt:Issuer"]
                ?? throw new InvalidOperationException(
                    "No se encontró la configuración Jwt:Issuer.");

            // Audience (audiencia): identifica quién debe consumir el token (el cliente o frontend).
            var jwtAudience = _configuration["Jwt:Audience"]
                ?? throw new InvalidOperationException(
                    "No se encontró la configuración Jwt:Audience.");

            // Duración del token en minutos. Si no está configurado, se usa 60 minutos por defecto.
            var durationInMinutes = int.TryParse(
                _configuration["Jwt:DurationInMinutes"],
                out var duration)
                    ? duration
                    : 60;

            // Calcula la fecha y hora exacta en que el token dejará de ser válido.
            // Se usa UTC para evitar problemas con zonas horarias.
            var expiration = DateTime.UtcNow.AddMinutes(durationInMinutes);

            // ── Claims ───────────────────────────────────────────────────────
            /*
             * ¿Qué es un "claim"?
             * Un claim es un par clave-valor que viaja DENTRO del token JWT (en el Payload).
             * No están cifrados (solo codificados en Base64), por lo que NO deben
             * contener información sensible como contraseñas.
             * Sirven para que el servidor (y el cliente) conozcan quién es el usuario
             * sin necesidad de consultar la base de datos en cada request.
             */
            var claims = new List<Claim>
            {
                // Sub (Subject): el identificador único del usuario (su Id en la BD de Identity).
                // Es el claim más importante; identifica de quién es el token.
                new Claim(JwtRegisteredClaimNames.Sub, user.Id),

                // UniqueName: el nombre de usuario (username/login) del sistema.
                new Claim(
                    JwtRegisteredClaimNames.UniqueName,
                    user.UserName ?? string.Empty),

                // Email: correo electrónico del usuario.
                new Claim(
                    JwtRegisteredClaimNames.Email,
                    user.Email ?? string.Empty),

                // Jti (JWT ID): identificador único de ESTE token específico.
                // Útil para implementar listas de tokens revocados (blacklists).
                new Claim(
                    JwtRegisteredClaimNames.Jti,
                    Guid.NewGuid().ToString()),

                // ClaimTypes.NameIdentifier: forma estándar de .NET de incluir el ID del usuario.
                // Muchos middlewares de ASP.NET Core lo leen con User.FindFirstValue(ClaimTypes.NameIdentifier).
                new Claim(
                    ClaimTypes.NameIdentifier,
                    user.Id),

                // ClaimTypes.Name: nombre de usuario legible. ASP.NET lo expone como User.Identity.Name.
                new Claim(
                    ClaimTypes.Name,
                    user.UserName ?? string.Empty),

                // Claims personalizados del dominio: nombre y apellido del usuario.
                // No son estándar de JWT; los definimos nosotros para tener
                // esos datos disponibles en el frontend sin hacer otro request.
                new Claim("nombre", user.Nombre),

                new Claim("apellido", user.Apellido)
            };

            // ── Claims opcionales según el tipo de usuario ────────────────────

            // Si el usuario es un Afiliado, se incluye su IdAfiliado en el token.
            // Así el frontend y la API saben a qué afiliado está vinculado sin ir a la BD.
            if (user.IdAfiliado.HasValue)
            {
                claims.Add(
                    new Claim(
                        "idAfiliado",
                        user.IdAfiliado.Value.ToString()));
            }

            // Si el usuario es un Prestador, se incluye su IdPrestador en el token.
            if (user.IdPrestador.HasValue)
            {
                claims.Add(
                    new Claim(
                        "idPrestador",
                        user.IdPrestador.Value.ToString()));
            }

            // ── Claims de roles ───────────────────────────────────────────────
            // Se agrega un claim ClaimTypes.Role por cada rol que tenga el usuario.
            // ASP.NET Core usa estos claims para evaluar [Authorize(Roles = "Auditor")].
            // En este sistema un usuario tiene un solo rol, pero el bucle lo soporta para múltiples.
            foreach (var role in roles)
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }

            // ── Firma del token ───────────────────────────────────────────────
            /*
             * SymmetricSecurityKey: convierte la clave secreta (string) en bytes
             * para usarla como clave criptográfica. Es "simétrica" porque la misma
             * clave firma y verifica el token (a diferencia de RSA que usa par público/privado).
             */
            var securityKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtKey));

            /*
             * SigningCredentials: combina la clave con el algoritmo de firma.
             * HmacSha256 (HMAC con SHA-256) es el estándar más usado para JWT simétrico.
             * Garantiza que nadie pueda falsificar el token sin conocer la clave secreta.
             */
            var credentials = new SigningCredentials(
                securityKey,
                SecurityAlgorithms.HmacSha256);

            // ── Construcción del token ────────────────────────────────────────
            /*
             * JwtSecurityToken: representa la estructura completa del JWT.
             *   - issuer:            quién emite el token (Jwt:Issuer de config).
             *   - audience:          quién lo consume (Jwt:Audience de config).
             *   - claims:            los datos del usuario que viajan en el payload.
             *   - expires:           fecha/hora de vencimiento del token.
             *   - signingCredentials: la clave y algoritmo para firmar.
             *
             * Internamente genera: header.payload (aún sin firmar).
             */
            var token = new JwtSecurityToken(
                issuer: jwtIssuer,
                audience: jwtAudience,
                claims: claims,
                expires: expiration,
                signingCredentials: credentials);

            /*
             * JwtSecurityTokenHandler().WriteToken(token):
             * Serializa el objeto JwtSecurityToken a su representación en string.
             * El resultado es el token final en formato:
             *   eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiIxMjM....<firma>
             *
             * Este string es el que se envía al cliente y que el cliente devuelve
             * en el header "Authorization: Bearer <tokenString>" en cada solicitud.
             */
            var tokenString =
                new JwtSecurityTokenHandler().WriteToken(token);

            // Task.FromResult convierte el resultado síncrono en una Task completada,
            // cumpliendo la firma async de la interfaz sin necesidad de await real.
            return Task.FromResult((tokenString, expiration));
        }
    }
}
