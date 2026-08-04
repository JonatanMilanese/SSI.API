// CONTRATO del repositorio de autenticación.
// Abstrae las operaciones de Identity (ASP.NET Core Identity) para el proceso de login.
// Permite que AuthService trabaje con esta interfaz sin depender directamente de UserManager<T>.
// Implementado por: AuthRepository (carpeta Repositories/).
// Registrado en Program.cs con: AddScoped<IAuthRepository, AuthRepository>()
using SSI.API.Models;

namespace SSI.API.Interfaces
{
    public interface IAuthRepository
    {
        // Busca un usuario por nombre de usuario O por correo electrónico (soporta ambos en el login).
        // Devuelve null si no se encuentra ningún usuario con ese dato.
        Task<ApplicationUser?> BuscarPorUsuarioOCorreoAsync(string usuario);

        // Verifica que la contraseña ingresada coincida con el hash almacenado en la BD.
        // Usa PasswordHasher de Identity internamente. Devuelve true si la contraseña es correcta.
        Task<bool> VerificarPasswordAsync(
            ApplicationUser user,
            string password);

        // Obtiene la lista de roles asignados al usuario (ej: ["Administrador"], ["Prestador"]).
        // Los roles se usan luego para incluirlos en el token JWT y controlar accesos.
        Task<IList<string>> ObtenerRolesAsync(ApplicationUser user);
    }
}