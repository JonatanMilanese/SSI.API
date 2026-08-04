// CONTRATO del repositorio de Prestaciones médicas.
// Una Prestación es el servicio médico que se autoriza (ej: "Consulta cardiológica", "Resonancia magnética").
// Cada prestación tiene un código único, tipo, importe base, tope anual y si requiere presupuesto.
// Los prestadores solo pueden ofrecer prestaciones que tengan asignadas (tabla PrestadorPrestacion).
// Implementado por: PrestacionRepository (carpeta Repositories/).
// Registrado en Program.cs con: AddScoped<IPrestacionRepository, PrestacionRepository>()
using SSI.API.Models;

namespace SSI.API.Interfaces
{
    public interface IPrestacionRepository
    {
        // Lista prestaciones paginadas con búsqueda por código o descripción.
        // incluirInactivas: en femenino porque "prestación" es femenino en español.
        Task<(List<Prestacion> Items, int TotalRegistros)>
            ObtenerPaginadoAsync(
                int pagina,
                int tamanioPagina,
                string? buscar,
                bool incluirInactivas);

        // Busca una prestación por su clave primaria. Devuelve null si no existe.
        Task<Prestacion?> ObtenerPorIdAsync(int id);

        // Verifica que el código de prestación no esté duplicado.
        // excluirId: al editar, ignora el propio registro.
        Task<bool> ExisteCodigoAsync(
            string codigo,
            int? excluirId = null);

        // Inserta una nueva prestación en la BD y devuelve la entidad con su Id.
        Task<Prestacion> CrearAsync(Prestacion prestacion);

        // Persiste los cambios de una prestación existente.
        Task ActualizarAsync(Prestacion prestacion);

        // Baja lógica: desactiva la prestación sin eliminarla (conserva historial de autorizaciones).
        Task BajaLogicaAsync(Prestacion prestacion);
    }
}