// =============================================================================
// PrestadorInstitucionRepository.cs
// CAPA DE ACCESO A DATOS — Repositorio de Relación Prestador-Institución
// =============================================================================
// Gestiona la tabla pivote que relaciona prestadores con las instituciones
// donde están habilitados para ejercer (relación N:M).
//
// Ejemplo: el Dr. Pérez puede operar en el Hospital Central Y en la Clínica
// del Sur. Cada combinación activa habilitada se registra aquí.
//
// Esta relación es validada en AutorizacionRepository.ExistePrestadorInstitucionActivaAsync()
// antes de crear una autorización: el prestador DEBE estar habilitado en la
// institución donde realizará la prestación.
// =============================================================================

using Microsoft.EntityFrameworkCore;
using SSI.API.Data;
using SSI.API.Interfaces;
using SSI.API.Models;

namespace SSI.API.Repositories
{
    public class PrestadorInstitucionRepository
        : IPrestadorInstitucionRepository
    {
        // DbContext inyectado por constructor.
        private readonly SsiContext _context;

        public PrestadorInstitucionRepository(
            SsiContext context)
        {
            _context = context;
        }

        // =====================================================================
        // ObtenerPaginadoAsync
        // Lista las relaciones prestador-institución con búsqueda y paginación.
        // Incluye los datos del prestador e institución (JOINs con Include).
        // La búsqueda se realiza sobre campos de ambas entidades relacionadas.
        // =====================================================================
        public async Task<(
            List<PrestadorInstitucion> Items,
            int TotalRegistros)>
            ObtenerPaginadoAsync(
                int pagina,
                int tamanioPagina,
                string? buscar,
                bool incluirInactivos)
        {
            var query = _context
                .PrestadoresInstituciones
                .AsNoTracking()
                // Include: carga el prestador y la institución relacionados.
                .Include(pi => pi.Prestador)
                .Include(pi => pi.Institucion)
                .AsQueryable();

            // Filtra solo relaciones activas si no se piden las inactivas.
            if (!incluirInactivos)
            {
                query = query.Where(
                    pi => pi.EsActivo);
            }

            // Búsqueda por código o nombre del prestador e institución.
            if (!string.IsNullOrWhiteSpace(buscar))
            {
                var texto = buscar.Trim();

                query = query.Where(pi =>
                    pi.Prestador.Codigo.Contains(texto) ||
                    pi.Prestador.Nombre.Contains(texto) ||
                    pi.Institucion.Codigo.Contains(texto) ||
                    pi.Institucion.Nombre.Contains(texto));
            }

            var totalRegistros =
                await query.CountAsync();

            // Ordenado por nombre de prestador y luego por institución.
            var items = await query
                .OrderBy(pi => pi.Prestador.Nombre)
                .ThenBy(pi => pi.Institucion.Nombre)
                .Skip(
                    (pagina - 1) *
                    tamanioPagina)
                .Take(tamanioPagina)
                .ToListAsync();

            return (items, totalRegistros);
        }

        // Obtiene una relación por su clave primaria, con datos completos
        // del prestador e institución vinculados.
        public async Task<PrestadorInstitucion?>
            ObtenerPorIdAsync(int id)
        {
            return await _context
                .PrestadoresInstituciones
                .Include(pi => pi.Prestador)
                .Include(pi => pi.Institucion)
                .FirstOrDefaultAsync(
                    pi =>
                        pi.IdPrestadorInstitucion ==
                        id);
        }

        // Verifica si ya existe una relación entre el prestador y la institución.
        // excluirId permite editar la relación sin falso positivo de duplicado.
        public async Task<bool> ExisteRelacionAsync(
            int idPrestador,
            int idInstitucion,
            int? excluirId = null)
        {
            return await _context
                .PrestadoresInstituciones
                .AnyAsync(pi =>
                    pi.IdPrestador == idPrestador &&
                    pi.IdInstitucion == idInstitucion &&
                    (!excluirId.HasValue ||
                     pi.IdPrestadorInstitucion !=
                     excluirId.Value));
        }

        // Verifica que el prestador exista en la BD (para validar FK).
        public async Task<bool> ExistePrestadorAsync(
            int idPrestador)
        {
            return await _context.Prestadores
                .AnyAsync(
                    p => p.IdPrestador ==
                         idPrestador);
        }

        // Verifica que la institución exista en la BD (para validar FK).
        public async Task<bool> ExisteInstitucionAsync(
            int idInstitucion)
        {
            return await _context.Instituciones
                .AnyAsync(
                    i => i.IdInstitucion ==
                         idInstitucion);
        }

        // Verifica que el prestador esté activo (además de existir).
        public async Task<bool> PrestadorActivoAsync(
            int idPrestador)
        {
            return await _context.Prestadores
                .AnyAsync(p =>
                    p.IdPrestador == idPrestador &&
                    p.EsActivo);
        }

        // Verifica que la institución esté activa (además de existir).
        public async Task<bool> InstitucionActivaAsync(
            int idInstitucion)
        {
            return await _context.Instituciones
                .AnyAsync(i =>
                    i.IdInstitucion == idInstitucion &&
                    i.EsActivo);
        }

        // Crea una nueva relación prestador-institución.
        public async Task<PrestadorInstitucion>
            CrearAsync(
                PrestadorInstitucion
                    prestadorInstitucion)
        {
            _context.PrestadoresInstituciones.Add(
                prestadorInstitucion);

            await _context.SaveChangesAsync();

            return prestadorInstitucion;
        }

        // Actualiza los datos de una relación existente.
        public async Task ActualizarAsync(
            PrestadorInstitucion
                prestadorInstitucion)
        {
            _context.PrestadoresInstituciones.Update(
                prestadorInstitucion);

            await _context.SaveChangesAsync();
        }

        // =====================================================================
        // BajaLogicaAsync
        // BAJA LÓGICA: desactiva la relación prestador-institución.
        // El prestador deja de estar habilitado en esa institución, pero el
        // historial de autorizaciones donde operó allí queda intacto.
        // =====================================================================
        public async Task BajaLogicaAsync(
            PrestadorInstitucion
                prestadorInstitucion)
        {
            // Marca la relación como inactiva (no se elimina físicamente).
            prestadorInstitucion.EsActivo = false;

            await _context.SaveChangesAsync();
        }
    }
}
