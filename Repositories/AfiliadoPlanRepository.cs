// =============================================================================
// AfiliadoPlanRepository.cs
// CAPA DE ACCESO A DATOS — Repositorio de Relación Afiliado-Plan
// =============================================================================
// Gestiona la asignación de planes de cobertura a los afiliados (relación N:M).
// Un afiliado puede tener múltiples planes a lo largo del tiempo, e incluso
// más de uno activo simultáneamente.
//
// RELACIÓN CON EL PROCESO DE AUTORIZACIÓN:
// ObtenerPlanMasBeneficiosoAsync (en AutorizacionRepository) consulta esta
// tabla para determinar qué plan de cobertura usar al calcular el coseguro
// de una autorización, considerando vigencias y el plan de menor costo
// para el afiliado.
//
// Campos temporales importantes:
//   - FechaAlta: desde cuándo el afiliado tiene ese plan.
//   - FechaBaja: hasta cuándo estuvo (null = aún vigente).
//   - EsActivo: flag de baja lógica.
// =============================================================================

using Microsoft.EntityFrameworkCore;
using SSI.API.Data;
using SSI.API.Interfaces;
using SSI.API.Models;

namespace SSI.API.Repositories
{
    public class AfiliadoPlanRepository
        : IAfiliadoPlanRepository
    {
        // DbContext inyectado por constructor.
        private readonly SsiContext _context;

        public AfiliadoPlanRepository(
            SsiContext context)
        {
            _context = context;
        }

        // =====================================================================
        // ObtenerPaginadoAsync
        // Lista las asignaciones de planes a afiliados con búsqueda y paginación.
        // Incluye datos del afiliado y del plan (JOINs con Include).
        // =====================================================================
        public async Task<(
            List<AfiliadoPlan> Items,
            int TotalRegistros)>
            ObtenerPaginadoAsync(
                int pagina,
                int tamanioPagina,
                string? buscar,
                bool incluirInactivos)
        {
            var query = _context.AfiliadosPlanes
                .AsNoTracking()
                // Carga el afiliado y el plan relacionados (equivale a JOINs).
                .Include(ap => ap.Afiliado)
                .Include(ap => ap.Plan)
                .AsQueryable();

            // Solo relaciones activas si no se piden las inactivas.
            if (!incluirInactivos)
            {
                query = query.Where(
                    ap => ap.EsActivo);
            }

            // Búsqueda por número/nombre del afiliado o código/nombre del plan.
            if (!string.IsNullOrWhiteSpace(buscar))
            {
                var texto = buscar.Trim();

                query = query.Where(ap =>
                    ap.Afiliado.NumeroAfiliado
                        .Contains(texto) ||

                    ap.Afiliado.Apellido
                        .Contains(texto) ||

                    ap.Afiliado.Nombre
                        .Contains(texto) ||

                    ap.Plan.Codigo
                        .Contains(texto) ||

                    ap.Plan.Nombre
                        .Contains(texto));
            }

            var totalRegistros =
                await query.CountAsync();

            // Ordenado por apellido y nombre del afiliado, luego por plan.
            var items = await query
                .OrderBy(ap => ap.Afiliado.Apellido)
                .ThenBy(ap => ap.Afiliado.Nombre)
                .ThenBy(ap => ap.Plan.Nombre)
                .Skip(
                    (pagina - 1) *
                    tamanioPagina)
                .Take(tamanioPagina)
                .ToListAsync();

            return (items, totalRegistros);
        }

        // Obtiene una asignación por su clave primaria, con afiliado y plan incluidos.
        public async Task<AfiliadoPlan?>
            ObtenerPorIdAsync(int id)
        {
            return await _context.AfiliadosPlanes
                .Include(ap => ap.Afiliado)
                .Include(ap => ap.Plan)
                .FirstOrDefaultAsync(
                    ap =>
                        ap.IdAfiliadoPlan == id);
        }

        // Verifica si ya existe la relación (para evitar asignar el mismo plan
        // dos veces al mismo afiliado). excluirId evita falso positivo al editar.
        public async Task<bool> ExisteRelacionAsync(
            int idAfiliado,
            int idPlan,
            int? excluirId = null)
        {
            return await _context.AfiliadosPlanes
                .AnyAsync(ap =>
                    ap.IdAfiliado == idAfiliado &&
                    ap.IdPlan == idPlan &&
                    (!excluirId.HasValue ||
                     ap.IdAfiliadoPlan !=
                     excluirId.Value));
        }

        // Verifica que el afiliado exista en la BD antes de asignarle un plan.
        public async Task<bool> ExisteAfiliadoAsync(
            int idAfiliado)
        {
            return await _context.Afiliados
                .AnyAsync(a =>
                    a.IdAfiliado == idAfiliado);
        }

        // Verifica que el plan exista en el catálogo antes de asignarlo.
        public async Task<bool> ExistePlanAsync(
            int idPlan)
        {
            return await _context.Planes
                .AnyAsync(p =>
                    p.IdPlan == idPlan);
        }

        // Verifica que el afiliado esté activo (no dado de baja).
        public async Task<bool> AfiliadoActivoAsync(
            int idAfiliado)
        {
            return await _context.Afiliados
                .AnyAsync(a =>
                    a.IdAfiliado == idAfiliado &&
                    a.EsActivo);
        }

        // Verifica que el plan esté activo (habilitado para cobertura).
        public async Task<bool> PlanActivoAsync(
            int idPlan)
        {
            return await _context.Planes
                .AnyAsync(p =>
                    p.IdPlan == idPlan &&
                    p.EsActivo);
        }

        // Crea una nueva asignación de plan a afiliado.
        // Retorna el objeto con el ID generado por la BD.
        public async Task<AfiliadoPlan> CrearAsync(
            AfiliadoPlan afiliadoPlan)
        {
            _context.AfiliadosPlanes.Add(
                afiliadoPlan);

            await _context.SaveChangesAsync();

            return afiliadoPlan;
        }

        // Actualiza una asignación existente (ej: cambiar FechaAlta o EsActivo).
        public async Task ActualizarAsync(
            AfiliadoPlan afiliadoPlan)
        {
            _context.AfiliadosPlanes.Update(
                afiliadoPlan);

            await _context.SaveChangesAsync();
        }

        // =====================================================================
        // BajaLogicaAsync
        // BAJA LÓGICA de la asignación de plan.
        // - EsActivo = false: la relación deja de ser considerada en el cálculo
        //   de cobertura de nuevas autorizaciones.
        // - FechaBaja: registra cuándo dejó de estar vigente esta asignación.
        //   Usa ??= → solo asigna si era null (preserva fecha si ya tenía una).
        //
        // El historial queda intacto: las autorizaciones emitidas mientras
        // el plan estaba activo siguen registradas con ese plan.
        // =====================================================================
        public async Task BajaLogicaAsync(
            AfiliadoPlan afiliadoPlan)
        {
            // Desactiva la relación afiliado-plan.
            afiliadoPlan.EsActivo = false;

            // Registra la fecha de baja del plan para el afiliado.
            afiliadoPlan.FechaBaja ??=
                DateTime.Today;

            await _context.SaveChangesAsync();
        }
    }
}
