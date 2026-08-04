// CONTRATO del repositorio de Instituciones.
// Una Institución es el establecimiento médico donde se realiza la prestación (clínica, sanatorio, hospital).
// Un prestador puede trabajar en múltiples instituciones (relación PrestadorInstitucion).
// Implementado por: InstitucionRepository (carpeta Repositories/).
// Registrado en Program.cs con: AddScoped<IInstitucionRepository, InstitucionRepository>()
using SSI.API.Models;

namespace SSI.API.Interfaces
{
    public interface IInstitucionRepository
    {
        // Obtiene una página de instituciones filtrable por búsqueda y estado activo/inactivo.
        // Nota: el parámetro se llama incluirInactivas (femenino) en coherencia con "institución".
        Task<(List<Institucion> Items, int TotalRegistros)>
            ObtenerPaginadoAsync(
                int pagina,
                int tamanioPagina,
                string? buscar,
                bool incluirInactivas);

        // Busca una institución por su clave primaria. Devuelve null si no existe.
        Task<Institucion?> ObtenerPorIdAsync(int id);

        // Verifica que el código de institución no esté duplicado.
        // excluirId: al editar, no choca consigo mismo.
        Task<bool> ExisteCodigoAsync(
            string codigo,
            int? excluirId = null);

        // Inserta una nueva institución en la BD y devuelve la entidad con su Id generado.
        Task<Institucion> CrearAsync(Institucion institucion);

        // Persiste los cambios sobre una institución existente.
        Task ActualizarAsync(Institucion institucion);

        // Baja lógica: desactiva la institución sin eliminarla de la BD.
        Task BajaLogicaAsync(Institucion institucion);
    }
}