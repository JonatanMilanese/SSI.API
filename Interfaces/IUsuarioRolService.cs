// CONTRATO del servicio de gestión de roles de usuarios.
// Separado de IUsuarioService por SRP: los roles y sus vínculos (a Afiliado o Prestador)
// tienen lógica compleja propia que merece su propio servicio.
// Implementado por: UsuarioRolService (carpeta Services/).
// Registrado en Program.cs con: AddScoped<IUsuarioRolService, UsuarioRolService>()
using SSI.API.DTOs.Usuarios;

namespace SSI.API.Interfaces
{
    public interface IUsuarioRolService
    {
        // Cambia el rol de un usuario. Solo puede hacerlo un Administrador.
        // Al cambiar el rol, puede vincularse o desvincularse el IdAfiliado o IdPrestador del usuario.
        // Ej: cambiar a rol "Afiliado" requiere indicar el IdAfiliado que se le vincula.
        // Devuelve el DTO completo del usuario con los datos actualizados.
        Task<UsuarioDetalleDto> CambiarRolAsync(
            string idUsuario,
            UsuarioCambiarRolDto dto,
            string idAdministradorSolicitante);
    }
}
