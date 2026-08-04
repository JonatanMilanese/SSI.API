// CONTRATO del repositorio de Usuarios del sistema.
// ApplicationUser es la clase de Identity que extiende IdentityUser con campos propios
// (Nombre, Apellido, IdAfiliado, IdPrestador, EsActivo, FechaAlta, FechaBaja).
// El repositorio de usuarios es "de solo lectura" para el listado: la creación y actualización
// se hacen via UserManager<T> de Identity, que maneja hashing de contraseñas y normalización.
// Implementado por: UsuarioRepository (carpeta Repositories/).
// Registrado en Program.cs con: AddScoped<IUsuarioRepository, UsuarioRepository>()
using SSI.API.Models;

namespace SSI.API.Interfaces
{
    public interface IUsuarioRepository
    {
        // Lista usuarios paginados con filtros por búsqueda, rol y estado activo.
        // El filtro por rol permite a un Admin ver solo "Prestadores" o solo "Afiliados".
        Task<(
            List<ApplicationUser> Items,
            int TotalRegistros)>
            ObtenerPaginadoAsync(
                int pagina,
                int tamanioPagina,
                string? buscar,
                string? rol,
                bool incluirInactivos);

        // Busca un usuario por su Id (GUID string de Identity). Devuelve null si no existe.
        Task<ApplicationUser?> ObtenerPorIdAsync(
            string id);
    }
}
