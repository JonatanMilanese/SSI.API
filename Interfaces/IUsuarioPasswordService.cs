// CONTRATO del servicio de gestión de contraseñas de usuarios.
// Separado en su propia interfaz para respetar el principio de Responsabilidad Única (SRP):
// IUsuarioService gestiona el CRUD de usuarios; IUsuarioPasswordService gestiona solo contraseñas.
// Implementado por: UsuarioPasswordService (carpeta Services/).
// Registrado en Program.cs con: AddScoped<IUsuarioPasswordService, UsuarioPasswordService>()
using SSI.API.DTOs.Usuarios;

namespace SSI.API.Interfaces
{
    public interface IUsuarioPasswordService
    {
        // El usuario cambia su propia contraseña. Requiere verificar la contraseña actual antes de cambiarla.
        // idUsuario: el Id del usuario autenticado extraído del token JWT.
        // dto: contiene PasswordActual, NuevaPassword y ConfirmarNuevaPassword.
        Task CambiarPasswordPropiaAsync(
            string idUsuario,
            UsuarioCambiarPasswordDto dto);

        // Un administrador resetea la contraseña de otro usuario (sin necesitar la contraseña actual).
        // idUsuario: usuario al que se le resetea la contraseña.
        // idAdministradorSolicitante: se valida que quien pide el reset tenga rol Admin.
        Task ResetearPasswordAsync(
            string idUsuario,
            UsuarioResetPasswordDto dto,
            string idAdministradorSolicitante);
    }
}
