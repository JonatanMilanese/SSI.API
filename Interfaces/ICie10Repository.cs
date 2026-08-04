// CONTRATO del repositorio de CIE-10 (Clasificación Internacional de Enfermedades, 10.ª revisión).
// CIE-10 es el catálogo de diagnósticos médicos internacionales. Cada registro tiene un código
// único (ej: "J06.9") y una descripción (ej: "Infección aguda de las vías respiratorias superiores").
// Se usa en autorizaciones y requerimientos para registrar el diagnóstico del afiliado.
// Implementado por: Cie10Repository (carpeta Repositories/).
// Registrado en Program.cs con: AddScoped<ICie10Repository, Cie10Repository>()
using SSI.API.Models;

namespace SSI.API.Interfaces
{
    public interface ICie10Repository
    {
        // Obtiene una página de códigos CIE-10 con búsqueda por código o descripción.
        Task<(List<Cie10> Items, int TotalRegistros)>
            ObtenerPaginadoAsync(
                int pagina,
                int tamanioPagina,
                string? buscar,
                bool incluirInactivos);

        // Busca un registro CIE-10 por su Id de BD. Devuelve null si no existe.
        Task<Cie10?> ObtenerPorIdAsync(int id);

        // Verifica si ya existe otro CIE-10 con ese código (los códigos deben ser únicos).
        // excluirId: al editar, ignora el propio registro para no colisionar consigo mismo.
        Task<bool> ExisteCodigoAsync(
            string codigo,
            int? excluirId = null);

        // Inserta un nuevo código CIE-10 en la BD y devuelve la entidad con su Id.
        Task<Cie10> CrearAsync(Cie10 cie10);

        // Persiste los cambios sobre un CIE-10 existente (código, descripción, capítulo, estado).
        Task ActualizarAsync(Cie10 cie10);

        // Baja lógica: desactiva el CIE-10 sin eliminarlo (conserva el historial de diagnósticos).
        Task BajaLogicaAsync(Cie10 cie10);
    }
}
