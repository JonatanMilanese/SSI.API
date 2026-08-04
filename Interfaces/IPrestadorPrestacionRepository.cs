// CONTRATO del repositorio de la relación Prestador-Prestación.
// PrestadorPrestacion es una tabla de unión que registra qué prestaciones puede ofrecer cada prestador.
// Al crear una autorización, se verifica que la prestación solicitada esté habilitada para ese prestador.
// Implementado por: PrestadorPrestacionRepository (carpeta Repositories/).
// Registrado en Program.cs con: AddScoped<IPrestadorPrestacionRepository, PrestadorPrestacionRepository>()
using SSI.API.Models;

namespace SSI.API.Interfaces
{
    public interface IPrestadorPrestacionRepository
    {
        // Lista las habilitaciones prestador-prestación paginadas y filtradas.
        Task<(
            List<PrestadorPrestacion> Items,
            int TotalRegistros)>
            ObtenerPaginadoAsync(
                int pagina,
                int tamanioPagina,
                string? buscar,
                bool incluirInactivos);

        // Busca una habilitación por su Id. Devuelve null si no existe.
        Task<PrestadorPrestacion?>
            ObtenerPorIdAsync(int id);

        // Verifica que no exista ya la misma combinación prestador+prestación (evita duplicados).
        // excluirId: al editar, ignora el propio registro.
        Task<bool> ExisteRelacionAsync(
            int idPrestador,
            int idPrestacion,
            int? excluirId = null);

        // Verifica que el prestador exista en la BD antes de crear la relación.
        Task<bool> ExistePrestadorAsync(
            int idPrestador);

        // Verifica que la prestación exista en la BD antes de crear la relación.
        Task<bool> ExistePrestacionAsync(
            int idPrestacion);

        // Confirma que el prestador está activo (no se puede habilitar una prestación a un prestador inactivo).
        Task<bool> PrestadorActivoAsync(
            int idPrestador);

        // Confirma que la prestación está activa (no se puede asignar una prestación inactiva).
        Task<bool> PrestacionActivaAsync(
            int idPrestacion);

        // Inserta la nueva habilitación prestador-prestación y devuelve la entidad con su Id.
        Task<PrestadorPrestacion> CrearAsync(
            PrestadorPrestacion prestadorPrestacion);

        // Persiste los cambios de una habilitación existente.
        Task ActualizarAsync(
            PrestadorPrestacion prestadorPrestacion);

        // Baja lógica: desactiva la habilitación sin eliminarla de la BD.
        Task BajaLogicaAsync(
            PrestadorPrestacion prestadorPrestacion);
    }
}
