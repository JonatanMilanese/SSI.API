// =============================================================================
// PlanRepository.cs
// CAPA DE ACCESO A DATOS — Repositorio de Planes de Cobertura
// =============================================================================
// Los planes de cobertura definen qué porcentaje de cada prestación médica
// paga la obra social y qué porcentaje paga el afiliado (coseguro).
//
// Campos importantes del modelo Plan:
//   - PorcentajeCoseguroAfiliado: % que paga el afiliado de su bolsillo.
//   - FechaVigenciaDesde / FechaVigenciaHasta: período de vigencia del plan.
//   - EsActivo: flag de baja lógica.
//
// La BAJA LÓGICA aquí registra FechaVigenciaHasta en lugar de FechaBaja,
// porque la "baja" de un plan equivale al fin de su período de vigencia.
// =============================================================================

using Microsoft.EntityFrameworkCore;
using SSI.API.Data;
using SSI.API.Interfaces;
using SSI.API.Models;

namespace SSI.API.Repositories
{
    public class PlanRepository : IPlanRepository
    {
        // DbContext inyectado por constructor.
        private readonly SsiContext _context;

        public PlanRepository(SsiContext context)
        {
            _context = context;
        }

        // =====================================================================
        // ObtenerPaginadoAsync
        // Lista los planes de cobertura con búsqueda y paginación.
        // Se puede buscar por código, nombre o descripción del plan.
        // =====================================================================
        public async Task<(List<Plan> Items, int TotalRegistros)>
            ObtenerPaginadoAsync(
                int pagina,
                int tamanioPagina,
                string? buscar,
                bool incluirInactivos)
        {
            // Consulta base con solo lectura.
            var query = _context.Planes
                .AsNoTracking()
                .AsQueryable();

            // Filtra solo planes activos si no se piden inactivos.
            if (!incluirInactivos)
            {
                query = query.Where(p => p.EsActivo);
            }

            // Búsqueda por código, nombre o descripción.
            if (!string.IsNullOrWhiteSpace(buscar))
            {
                var texto = buscar.Trim();

                query = query.Where(p =>
                    p.Codigo.Contains(texto) ||
                    p.Nombre.Contains(texto) ||
                    p.Descripcion.Contains(texto));
            }

            var totalRegistros = await query.CountAsync();

            // Ordenado por código, con paginación.
            var items = await query
                .OrderBy(p => p.Codigo)
                .Skip((pagina - 1) * tamanioPagina)
                .Take(tamanioPagina)
                .ToListAsync();

            return (items, totalRegistros);
        }

        // Obtiene un plan por clave primaria. Sin AsNoTracking para
        // permitir modificaciones posteriores.
        public async Task<Plan?> ObtenerPorIdAsync(int id)
        {
            return await _context.Planes
                .FirstOrDefaultAsync(p => p.IdPlan == id);
        }

        // Valida unicidad del código de plan antes de crear o actualizar.
        // excluirId evita falso positivo al editar el mismo registro.
        public async Task<bool> ExisteCodigoAsync(
            string codigo,
            int? excluirId = null)
        {
            var codigoNormalizado = codigo.Trim();

            return await _context.Planes.AnyAsync(p =>
                p.Codigo == codigoNormalizado &&
                (!excluirId.HasValue ||
                 p.IdPlan != excluirId.Value));
        }

        // Inserta un nuevo plan de cobertura. Retorna el plan con ID asignado.
        public async Task<Plan> CrearAsync(Plan plan)
        {
            _context.Planes.Add(plan);
            await _context.SaveChangesAsync();

            return plan;
        }

        // Actualiza todos los campos de un plan existente.
        public async Task ActualizarAsync(Plan plan)
        {
            _context.Planes.Update(plan);
            await _context.SaveChangesAsync();
        }

        // =====================================================================
        // BajaLogicaAsync
        // BAJA LÓGICA del plan de cobertura:
        //   - EsActivo = false: el plan ya no se ofrecerá a nuevos afiliados
        //     ni se usará en el cálculo de cobertura de nuevas autorizaciones.
        //   - FechaVigenciaHasta: se establece a hoy si no tenía fecha de fin.
        //     Esto tiene sentido semántico: la "baja" del plan equivale al fin
        //     de su vigencia temporal.
        //
        // Los afiliados que ya tienen este plan asignado conservan el registro
        // histórico, pero ObtenerPlanMasBeneficiosoAsync no los considerará
        // si el plan está inactivo o vencido.
        // =====================================================================
        public async Task BajaLogicaAsync(Plan plan)
        {
            // Desactiva el plan (no aparece en búsquedas normales).
            plan.EsActivo = false;

            // Registra la fecha de fin de vigencia si no tenía una asignada.
            plan.FechaVigenciaHasta ??= DateTime.Today;

            await _context.SaveChangesAsync();
        }
    }
}
