/*
 * ============================================================
 * UsuarioPasswordService.cs - Servicio de gestión de contraseñas
 * ============================================================
 *
 * ¿Qué hace este servicio?
 * Gestiona las dos formas de cambiar contraseñas en el sistema:
 *
 *   1. CambiarPasswordPropiaAsync: el usuario cambia su PROPIA contraseña.
 *      - Debe conocer su contraseña actual (prueba que tiene acceso a la cuenta).
 *      - La nueva debe ser diferente a la actual.
 *      - Solo aplica sobre usuarios activos.
 *
 *   2. ResetearPasswordAsync: el Administrador resetea la contraseña de OTRO usuario.
 *      - No necesita conocer la contraseña anterior del usuario.
 *      - Un Administrador no puede resetear su propia contraseña desde aquí
 *        (debe usar el cambio de contraseña personal).
 *      - Solo aplica sobre usuarios activos.
 *
 * ¿Por qué son operaciones separadas?
 * Desde el punto de vista de seguridad, "cambio propio" y "reset admin" son
 * procesos distintos con flujos diferentes en Identity:
 *   - Cambio propio: ChangePasswordAsync (requiere la contraseña actual).
 *   - Reset admin: GeneratePasswordResetTokenAsync + ResetPasswordAsync
 *     (no requiere la contraseña anterior, usa un token temporal interno).
 *
 * En ambos casos se actualiza el SecurityStamp al finalizar para invalidar
 * sesiones previas (tokens JWT emitidos antes del cambio de contraseña).
 * ============================================================
 */

using Microsoft.AspNetCore.Identity;
using SSI.API.DTOs.Usuarios;
using SSI.API.Interfaces;
using SSI.API.Models;

namespace SSI.API.Services
{
    public class UsuarioPasswordService
        : IUsuarioPasswordService
    {
        // UserManager de Identity: provee todos los métodos para gestionar usuarios
        // y contraseñas, incluyendo el hashing automático.
        private readonly UserManager<ApplicationUser>
            _userManager;

        public UsuarioPasswordService(
            UserManager<ApplicationUser> userManager)
        {
            _userManager = userManager;
        }

        /*
         * CambiarPasswordPropiaAsync: el usuario autenticado cambia su propia contraseña.
         *
         * Flujo:
         *   1. Valida que el ID del usuario autenticado sea válido.
         *   2. Busca el usuario en Identity.
         *   3. Verifica que la cuenta esté activa.
         *   4. Verifica que la contraseña actual sea correcta (CheckPasswordAsync).
         *   5. Verifica que la nueva contraseña sea diferente a la actual.
         *   6. Cambia la contraseña usando Identity (ChangePasswordAsync).
         *   7. Actualiza el SecurityStamp para invalidar sesiones anteriores.
         *
         * Parámetros:
         *   - idUsuario:  ID del usuario autenticado (extraído del token JWT).
         *   - dto:        contiene la contraseña actual y la nueva contraseña.
         */
        public async Task CambiarPasswordPropiaAsync(
            string idUsuario,
            UsuarioCambiarPasswordDto dto)
        {
            // El ID del usuario debe venir del token JWT; si está vacío hay un problema de autenticación.
            if (string.IsNullOrWhiteSpace(idUsuario))
            {
                throw new UnauthorizedAccessException(
                    "No se pudo identificar al usuario autenticado.");
            }

            // Busca el usuario en Identity por su ID (clave primaria en AspNetUsers).
            var usuario =
                await _userManager.FindByIdAsync(
                    idUsuario);

            if (usuario is null)
            {
                throw new KeyNotFoundException(
                    "No se encontró el usuario.");
            }

            // Un usuario inactivo (dado de baja) no puede cambiar su contraseña.
            if (!usuario.EsActivo)
            {
                throw new InvalidOperationException(
                    "El usuario se encuentra inactivo.");
            }

            // Verifica que la contraseña actual ingresada sea correcta antes de permitir el cambio.
            // CheckPasswordAsync compara el hash de la contraseña ingresada con el almacenado.
            var passwordCorrecta =
                await _userManager.CheckPasswordAsync(
                    usuario,
                    dto.PasswordActual);

            if (!passwordCorrecta)
            {
                throw new InvalidOperationException(
                    "La contraseña actual es incorrecta.");
            }

            // Regla de negocio: la nueva contraseña debe ser diferente a la actual.
            // Evita que el usuario "cambie" su contraseña por la misma sin ningún beneficio.
            if (dto.PasswordActual ==
                dto.NuevaPassword)
            {
                throw new InvalidOperationException(
                    "La nueva contraseña debe ser diferente " +
                    "de la contraseña actual.");
            }

            // ChangePasswordAsync: método de Identity que:
            //   - Verifica internamente la contraseña actual.
            //   - Hashea la nueva contraseña.
            //   - Guarda el nuevo hash en la columna PasswordHash de AspNetUsers.
            var resultado =
                await _userManager.ChangePasswordAsync(
                    usuario,
                    dto.PasswordActual,
                    dto.NuevaPassword);

            if (!resultado.Succeeded)
            {
                // Convierte los errores de Identity (ej. política de contraseñas) a mensajes legibles.
                throw new InvalidOperationException(
                    ConstruirMensajeIdentity(resultado));
            }

            /*
             * Invalida tokens y datos de seguridad
             * anteriores administrados por Identity.
             */
            // UpdateSecurityStampAsync cambia el SecurityStamp (un GUID aleatorio almacenado en el usuario).
            // Esto invalida cualquier cookie de sesión o token de seguridad emitido anteriormente.
            // En este sistema el control principal es el JWT (que no se invalida automáticamente),
            // pero actualizar el stamp es una buena práctica de seguridad.
            var resultadoStamp =
                await _userManager
                    .UpdateSecurityStampAsync(usuario);

            if (!resultadoStamp.Succeeded)
            {
                throw new InvalidOperationException(
                    ConstruirMensajeIdentity(
                        resultadoStamp));
            }
        }

        /*
         * ResetearPasswordAsync: el Administrador establece una nueva contraseña
         * para otro usuario SIN necesitar conocer la contraseña anterior.
         *
         * Flujo:
         *   1. Valida que los IDs sean válidos y que no sean el mismo usuario (no se puede
         *      resetear la propia contraseña desde aquí).
         *   2. Busca el usuario destino en Identity.
         *   3. Verifica que la cuenta esté activa.
         *   4. Identity genera un token temporal de restablecimiento interno.
         *   5. Usa ese token para establecer la nueva contraseña (ResetPasswordAsync).
         *   6. Actualiza el SecurityStamp.
         *
         * Parámetros:
         *   - idUsuario:                  ID del usuario cuya contraseña se va a resetear.
         *   - dto:                        contiene la nueva contraseña.
         *   - idAdministradorSolicitante: ID del Administrador que hace la operación.
         */
        public async Task ResetearPasswordAsync(
            string idUsuario,
            UsuarioResetPasswordDto dto,
            string idAdministradorSolicitante)
        {
            if (string.IsNullOrWhiteSpace(idUsuario))
            {
                throw new InvalidOperationException(
                    "El identificador del usuario no es válido.");
            }

            // El ID del Administrador también debe ser válido.
            if (string.IsNullOrWhiteSpace(
                    idAdministradorSolicitante))
            {
                throw new UnauthorizedAccessException(
                    "No se pudo identificar al Administrador.");
            }

            // Un Administrador no puede resetear su propia contraseña desde este endpoint.
            // Debe usar CambiarPasswordPropiaAsync (que requiere conocer la contraseña actual).
            if (idUsuario ==
                idAdministradorSolicitante)
            {
                throw new InvalidOperationException(
                    "Para modificar su propia contraseña, " +
                    "utilice el cambio de contraseña personal.");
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

            // No tiene sentido resetear la contraseña de un usuario inactivo.
            if (!usuario.EsActivo)
            {
                throw new InvalidOperationException(
                    "No se puede restablecer la contraseña " +
                    "de un usuario inactivo.");
            }

            /*
             * Identity genera un token seguro para realizar
             * el restablecimiento sin conocer la contraseña anterior.
             */
            // GeneratePasswordResetTokenAsync genera un token de uso único firmado por Identity.
            // En el flujo estándar este token se enviaría al email del usuario para que él lo use.
            // Aquí el Administrador lo usa directamente para hacer el reset de forma administrativa.
            var token =
                await _userManager
                    .GeneratePasswordResetTokenAsync(
                        usuario);

            // ResetPasswordAsync usa el token generado para establecer la nueva contraseña.
            // No requiere la contraseña anterior. Identity hashea la nueva contraseña
            // y la guarda en PasswordHash de AspNetUsers.
            var resultado =
                await _userManager.ResetPasswordAsync(
                    usuario,
                    token,
                    dto.NuevaPassword);

            if (!resultado.Succeeded)
            {
                throw new InvalidOperationException(
                    ConstruirMensajeIdentity(resultado));
            }

            // Actualiza el SecurityStamp para invalidar sesiones previas del usuario
            // cuya contraseña fue reseteada por el Administrador.
            var resultadoStamp =
                await _userManager
                    .UpdateSecurityStampAsync(usuario);

            if (!resultadoStamp.Succeeded)
            {
                throw new InvalidOperationException(
                    ConstruirMensajeIdentity(
                        resultadoStamp));
            }
        }

        /*
         * ConstruirMensajeIdentity: agrupa los errores de Identity en un único mensaje.
         * Usa Distinct para evitar mensajes duplicados cuando hay múltiples errores del mismo tipo.
         */
        private static string ConstruirMensajeIdentity(
            IdentityResult resultado)
        {
            var errores =
                resultado.Errors
                    .Select(
                        error =>
                            TraducirErrorIdentity(
                                error.Code,
                                error.Description))
                    .Distinct();

            return string.Join(
                " ",
                errores);
        }

        /*
         * TraducirErrorIdentity: traduce los códigos de error de Identity al español.
         * Estos códigos son constantes definidas por el framework de ASP.NET Core Identity.
         * Se usa pattern matching (switch expression) para mayor legibilidad.
         */
        private static string TraducirErrorIdentity(
            string codigo,
            string descripcion)
        {
            return codigo switch
            {
                // Error al verificar la contraseña actual en ChangePasswordAsync.
                "PasswordMismatch" =>
                    "La contraseña actual es incorrecta.",

                // La nueva contraseña es más corta que el mínimo configurado (ej. 8 caracteres).
                "PasswordTooShort" =>
                    "La contraseña es demasiado corta.",

                // La política de contraseñas exige al menos un número.
                "PasswordRequiresDigit" =>
                    "La contraseña debe contener " +
                    "al menos un número.",

                // La política exige al menos una letra minúscula.
                "PasswordRequiresLower" =>
                    "La contraseña debe contener " +
                    "al menos una letra minúscula.",

                // La política exige al menos una letra mayúscula.
                "PasswordRequiresUpper" =>
                    "La contraseña debe contener " +
                    "al menos una letra mayúscula.",

                // La política exige al menos un carácter especial (!, @, #, etc.).
                "PasswordRequiresNonAlphanumeric" =>
                    "La contraseña debe contener " +
                    "al menos un símbolo.",

                // La política exige que la contraseña tenga N caracteres únicos distintos.
                "PasswordRequiresUniqueChars" =>
                    "La contraseña no tiene suficientes " +
                    "caracteres diferentes.",

                // El token de restablecimiento no es válido o expiró.
                "InvalidToken" =>
                    "El token de restablecimiento no es válido.",

                // Para cualquier otro error, se usa la descripción original del framework.
                _ =>
                    descripcion
            };
        }
    }
}
