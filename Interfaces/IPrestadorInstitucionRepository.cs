// CONTRATO del repositorio de la relación Prestador-Institución.
// PrestadorInstitucion es una tabla de unión que registra en qué instituciones trabaja cada prestador.
// Esto es fundamental para validar solicitudes: al crear una autorización se controla que
// el prestador esté habilitado en la institución indicada.
// Implementado por: PrestadorInstitucionRepository (carpeta Repositories/).
// Registrado en Program.cs con: AddScoped<IPrestadorInstitucionRepository, PrestadorInstitucionRepository>()
using SSI.API.Models;

namespace SSI.API.Interfaces
{
    public interface IPrestadorInstitucionRepository
    {
        // Lista las relaciones prestador-institución paginadas y filtradas.
        Task<(
            List<PrestadorInstitucion> Items,
            int TotalRegistros)>
            ObtenerPaginadoAsync(
                int pagina,
                int tamanioPagina,
                string? buscar,
                bool incluirInactivos);

        // Busca una relación prestador-institución por su Id. Devuelve null si no existe.
        Task<PrestadorInstitucion?>
            ObtenerPorIdAsync(int id);

        // Verifica que ya no exista la misma combinación prestador+institución (evita duplicados).
        // excluirId: al editar, ignora el propio registro.
        Task<bool> ExisteRelacionAsync(
            int idPrestador,
            int idInstitucion,
            int? excluirId = null);

        // Verifica que el prestador exista en la BD antes de crear la relación.
        Task<bool> ExistePrestadorAsync(
            int idPrestador);

        // Verifica que la institución exista en la BD antes de crear la relación.
        Task<bool> ExisteInstitucionAsync(
            int idInstitucion);

        // Confirma que el prestador está activo (no se puede vincular un prestador inactivo).
        Task<bool> PrestadorActivoAsync(
            int idPrestador);

        // Confirma que la institución está activa (no se puede vincular una institución inactiva).
        Task<bool> InstitucionActivaAsync(
            int idInstitucion);

        // Inserta una nueva relación prestador-institución y devuelve la entidad con su Id.
        Task<PrestadorInstitucion> CrearAsync(
            PrestadorInstitucion prestadorInstitucion);

        // Persiste los cambios de una relación prestador-institución existente.
        Task ActualizarAsync(
            PrestadorInstitucion prestadorInstitucion);

        // Baja lógica: desactiva la relación sin eliminarla de la BD.
        Task BajaLogicaAsync(
            PrestadorInstitucion prestadorInstitucion);
    }
}
