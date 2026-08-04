// =============================================================================
// InstitucionRepository.cs
// CAPA DE ACCESO A DATOS — Repositorio de Instituciones
// =============================================================================
// Las instituciones son los establecimientos de salud donde los prestadores
// realizan las prestaciones: hospitales, clínicas, sanatorios, laboratorios,
// centros de diagnóstico, etc.
//
// Una institución puede tener múltiples prestadores habilitados para operar
// en ella (relación N:M a través de PrestadorInstitucion).
// =============================================================================

using Microsoft.EntityFrameworkCore;
using SSI.API.Data;
using SSI.API.Interfaces;
using SSI.API.Models;

namespace SSI.API.Repositories
{
    public class InstitucionRepository : IInstitucionRepository
    {
        // DbContext inyectado por constructor.
        private readonly SsiContext _context;

        public InstitucionRepository(SsiContext context)
        {
            _context = context;
        }

        // =====================================================================
        // ObtenerPaginadoAsync
        // Lista instituciones con búsqueda y paginación.
        // Se puede buscar por código, nombre, tipo de institución y localidad.
        // TipoInstitucion y Localidad son nullable → se protegen con != null.
        // =====================================================================
        public async Task<(List<Institucion> Items, int TotalRegistros)>
            ObtenerPaginadoAsync(
                int pagina,
                int tamanioPagina,
                string? buscar,
                bool incluirInactivas)
        {
            var query = _context.Instituciones
                .AsNoTracking()
                .AsQueryable();

            // Solo instituciones activas si no se piden las inactivas.
            if (!incluirInactivas)
            {
                query = query.Where(i => i.EsActivo);
            }

            // Búsqueda en código, nombre, tipo y localidad.
            if (!string.IsNullOrWhiteSpace(buscar))
            {
                var texto = buscar.Trim();

                query = query.Where(i =>
                    i.Codigo.Contains(texto) ||
                    i.Nombre.Contains(texto) ||
                    // TipoInstitucion puede ser null en la BD.
                    (i.TipoInstitucion != null &&
                     i.TipoInstitucion.Contains(texto)) ||
                    // Localidad también puede ser null.
                    (i.Localidad != null &&
                     i.Localidad.Contains(texto)));
            }

            var totalRegistros = await query.CountAsync();

            // Ordenado por código, paginado.
            var items = await query
                .OrderBy(i => i.Codigo)
                .Skip((pagina - 1) * tamanioPagina)
                .Take(tamanioPagina)
                .ToListAsync();

            return (items, totalRegistros);
        }

        // Obtiene una institución por su clave primaria.
        public async Task<Institucion?> ObtenerPorIdAsync(int id)
        {
            return await _context.Instituciones
                .FirstOrDefaultAsync(
                    i => i.IdInstitucion == id);
        }

        // Valida unicidad del código antes de crear o editar.
        public async Task<bool> ExisteCodigoAsync(
            string codigo,
            int? excluirId = null)
        {
            var codigoNormalizado = codigo.Trim();

            return await _context.Instituciones.AnyAsync(i =>
                i.Codigo == codigoNormalizado &&
                (!excluirId.HasValue ||
                 i.IdInstitucion != excluirId.Value));
        }

        // Inserta una nueva institución y retorna el objeto con ID asignado.
        public async Task<Institucion> CrearAsync(
            Institucion institucion)
        {
            _context.Instituciones.Add(institucion);

            await _context.SaveChangesAsync();

            return institucion;
        }

        // Actualiza los datos de una institución existente.
        public async Task ActualizarAsync(
            Institucion institucion)
        {
            _context.Instituciones.Update(institucion);

            await _context.SaveChangesAsync();
        }

        // =====================================================================
        // BajaLogicaAsync
        // BAJA LÓGICA: desactiva la institución.
        // Una institución inactiva no puede ser seleccionada en nuevas
        // autorizaciones, pero los registros históricos quedan intactos.
        // No tiene campo FechaBaja en el modelo, solo EsActivo.
        // =====================================================================
        public async Task BajaLogicaAsync(
            Institucion institucion)
        {
            // Desactiva la institución (no elimina el registro).
            institucion.EsActivo = false;

            await _context.SaveChangesAsync();
        }
    }
}
