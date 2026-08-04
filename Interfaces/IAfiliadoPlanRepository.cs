// CONTRATO del repositorio de la relación Afiliado-Plan.
// AfiliadoPlan es una tabla de unión: representa qué plan de cobertura tiene asignado un afiliado.
// Un afiliado puede tener varios planes en distintos períodos, pero solo uno activo es el vigente.
// Implementado por: AfiliadoPlanRepository (carpeta Repositories/).
// Registrado en Program.cs con: AddScoped<IAfiliadoPlanRepository, AfiliadoPlanRepository>()
using SSI.API.Models;

namespace SSI.API.Interfaces
{
    public interface IAfiliadoPlanRepository
    {
        // Obtiene una página de asignaciones afiliado-plan con búsqueda y filtro de activos.
        // Devuelve tupla: lista de items + total de registros para la paginación.
        Task<(
            List<AfiliadoPlan> Items,
            int TotalRegistros)>
            ObtenerPaginadoAsync(
                int pagina,
                int tamanioPagina,
                string? buscar,
                bool incluirInactivos);

        // Busca una asignación afiliado-plan por su Id. Devuelve null si no existe.
        Task<AfiliadoPlan?> ObtenerPorIdAsync(int id);

        // Verifica si ya existe la combinación afiliado+plan (evita duplicados en la tabla de unión).
        // excluirId: al editar, ignora el propio registro para no colisionar consigo mismo.
        Task<bool> ExisteRelacionAsync(
            int idAfiliado,
            int idPlan,
            int? excluirId = null);

        // Verifica que el afiliado exista en la BD antes de asignarle un plan.
        Task<bool> ExisteAfiliadoAsync(
            int idAfiliado);

        // Verifica que el plan exista en la BD antes de asignárselo a un afiliado.
        Task<bool> ExistePlanAsync(
            int idPlan);

        // Confirma que el afiliado tiene EsActivo=true (no se puede asignar plan a un afiliado inactivo).
        Task<bool> AfiliadoActivoAsync(
            int idAfiliado);

        // Confirma que el plan tiene EsActivo=true (no se puede asignar un plan inactivo).
        Task<bool> PlanActivoAsync(
            int idPlan);

        // Inserta una nueva asignación afiliado-plan y devuelve la entidad con su Id.
        Task<AfiliadoPlan> CrearAsync(
            AfiliadoPlan afiliadoPlan);

        // Persiste los cambios sobre una asignación afiliado-plan existente.
        Task ActualizarAsync(
            AfiliadoPlan afiliadoPlan);

        // Baja lógica: marca la asignación como inactiva sin eliminarla de la BD.
        Task BajaLogicaAsync(
            AfiliadoPlan afiliadoPlan);
    }
}
