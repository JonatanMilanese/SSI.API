// CONTRATO del repositorio de Planes de cobertura médica.
// Un Plan define los beneficios de cobertura de la obra social (ej: Plan Básico, Plan Súper).
// Cada plan tiene un porcentaje de coseguro que determina cuánto paga el afiliado y cuánto la OS.
// Los afiliados se asignan a un plan a través de la tabla AfiliadoPlan.
// Implementado por: PlanRepository (carpeta Repositories/).
// Registrado en Program.cs con: AddScoped<IPlanRepository, PlanRepository>()
using SSI.API.Models;

namespace SSI.API.Interfaces
{
    public interface IPlanRepository
    {
        // Lista planes paginados con búsqueda por código o nombre, y filtro de activos.
        Task<(List<Plan> Items, int TotalRegistros)>
            ObtenerPaginadoAsync(
                int pagina,
                int tamanioPagina,
                string? buscar,
                bool incluirInactivos);

        // Busca un plan por su clave primaria. Devuelve null si no existe.
        Task<Plan?> ObtenerPorIdAsync(int id);

        // Verifica unicidad del código del plan antes de crear o actualizar.
        // excluirId: al editar, ignora el propio registro.
        Task<bool> ExisteCodigoAsync(
            string codigo,
            int? excluirId = null);

        // Inserta un nuevo plan en la BD y devuelve la entidad con su Id.
        Task<Plan> CrearAsync(Plan plan);

        // Persiste los cambios de un plan existente en la BD.
        Task ActualizarAsync(Plan plan);

        // Baja lógica: desactiva el plan sin eliminarlo (preserva el historial de autorizaciones).
        Task BajaLogicaAsync(Plan plan);
    }
}