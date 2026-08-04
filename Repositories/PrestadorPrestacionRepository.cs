// =============================================================================
// PrestadorPrestacionRepository.cs
// CAPA DE ACCESO A DATOS — Repositorio de Relación Prestador-Prestación
// =============================================================================
// Gestiona la tabla pivote que indica qué prestaciones puede ofrecer cada
// prestador (relación N:M entre Prestadores y Prestaciones).
//
// Ejemplo: el Dr. Pérez (cardiólogo) puede realizar:
//   - "Consulta cardiológica" (código 0301001)
//   - "Electrocardiograma" (código 0401001)
//   Pero NO puede hacer "Cirugía de cadera" sin estar habilitado.
//
// Esta relación se valida en AutorizacionRepository.ExistePrestadorPrestacionActivaAsync()
// antes de crear una autorización: el prestador DEBE estar habilitado para
// la prestación que solicita autorizar.
// =============================================================================

using Microsoft.EntityFrameworkCore;
using SSI.API.Data;
using SSI.API.Interfaces;
using SSI.API.Models;

namespace SSI.API.Repositories
{
    public class PrestadorPrestacionRepository
        : IPrestadorPrestacionRepository
    {
        // DbContext inyectado por constructor.
        private readonly SsiContext _context;

        public PrestadorPrestacionRepository(
            SsiContext context)
        {
            _context = context;
        }

        // =====================================================================
        // ObtenerPaginadoAsync
        // Lista las relaciones prestador-prestación con búsqueda y paginación.
        // Incluye datos del prestador y de la prestación (JOINs con Include).
        // =====================================================================
        public async Task<(
            List<PrestadorPrestacion> Items,
            int TotalRegistros)>
            ObtenerPaginadoAsync(
                int pagina,
                int tamanioPagina,
                string? buscar,
                bool incluirInactivos)
        {
            var query = _context
                .PrestadoresPrestaciones
                .AsNoTracking()
                // Carga el prestador y la prestación relacionados.
                .Include(pp => pp.Prestador)
                .Include(pp => pp.Prestacion)
                .AsQueryable();

            // Filtra solo relaciones activas si no se piden las inactivas.
            if (!incluirInactivos)
            {
                query = query.Where(
                    pp => pp.EsActivo);
            }

            // Búsqueda por código o nombre del prestador, o código/descripción de la prestación.
            if (!string.IsNullOrWhiteSpace(buscar))
            {
                var texto = buscar.Trim();

                query = query.Where(pp =>
                    pp.Prestador.Codigo.Contains(texto) ||
                    pp.Prestador.Nombre.Contains(texto) ||
                    pp.Prestacion.Codigo.Contains(texto) ||
                    pp.Prestacion.Descripcion.Contains(texto));
            }

            var totalRegistros =
                await query.CountAsync();

            // Ordenado por nombre de prestador y luego por código de prestación.
            var items = await query
                .OrderBy(pp => pp.Prestador.Nombre)
                .ThenBy(pp => pp.Prestacion.Codigo)
                .Skip(
                    (pagina - 1) *
                    tamanioPagina)
                .Take(tamanioPagina)
                .ToListAsync();

            return (items, totalRegistros);
        }

        // Obtiene una relación por su clave primaria, con datos completos.
        public async Task<PrestadorPrestacion?>
            ObtenerPorIdAsync(int id)
        {
            return await _context
                .PrestadoresPrestaciones
                .Include(pp => pp.Prestador)
                .Include(pp => pp.Prestacion)
                .FirstOrDefaultAsync(
                    pp =>
                        pp.IdPrestadorPrestacion ==
                        id);
        }

        // Verifica si ya existe la relación para evitar duplicados.
        // excluirId evita falso positivo al editar la misma relación.
        public async Task<bool> ExisteRelacionAsync(
            int idPrestador,
            int idPrestacion,
            int? excluirId = null)
        {
            return await _context
                .PrestadoresPrestaciones
                .AnyAsync(pp =>
                    pp.IdPrestador == idPrestador &&
                    pp.IdPrestacion == idPrestacion &&
                    (!excluirId.HasValue ||
                     pp.IdPrestadorPrestacion !=
                     excluirId.Value));
        }

        // Verifica que el prestador exista (validación de FK antes de crear relación).
        public async Task<bool> ExistePrestadorAsync(
            int idPrestador)
        {
            return await _context.Prestadores
                .AnyAsync(
                    p =>
                        p.IdPrestador ==
                        idPrestador);
        }

        // Verifica que la prestación exista en el catálogo (validación de FK).
        public async Task<bool> ExistePrestacionAsync(
            int idPrestacion)
        {
            return await _context.Prestaciones
                .AnyAsync(
                    p =>
                        p.IdPrestacion ==
                        idPrestacion);
        }

        // Verifica que el prestador esté activo (habilitado en el sistema).
        public async Task<bool> PrestadorActivoAsync(
            int idPrestador)
        {
            return await _context.Prestadores
                .AnyAsync(p =>
                    p.IdPrestador == idPrestador &&
                    p.EsActivo);
        }

        // Verifica que la prestación esté activa (disponible para autorización).
        public async Task<bool> PrestacionActivaAsync(
            int idPrestacion)
        {
            return await _context.Prestaciones
                .AnyAsync(p =>
                    p.IdPrestacion == idPrestacion &&
                    p.EsActivo);
        }

        // Crea una nueva relación prestador-prestación.
        public async Task<PrestadorPrestacion>
            CrearAsync(
                PrestadorPrestacion
                    prestadorPrestacion)
        {
            _context.PrestadoresPrestaciones.Add(
                prestadorPrestacion);

            await _context.SaveChangesAsync();

            return prestadorPrestacion;
        }

        // Actualiza una relación existente (ej: cambiar el estado a inactivo).
        public async Task ActualizarAsync(
            PrestadorPrestacion
                prestadorPrestacion)
        {
            _context.PrestadoresPrestaciones.Update(
                prestadorPrestacion);

            await _context.SaveChangesAsync();
        }

        // =====================================================================
        // BajaLogicaAsync
        // BAJA LÓGICA: desactiva la habilitación del prestador para esa prestación.
        // El prestador ya no podrá solicitar autorizaciones de esa prestación,
        // pero el historial de autorizaciones anteriores queda intacto.
        // =====================================================================
        public async Task BajaLogicaAsync(
            PrestadorPrestacion
                prestadorPrestacion)
        {
            // Desactiva la relación (no elimina el registro).
            prestadorPrestacion.EsActivo = false;

            await _context.SaveChangesAsync();
        }
    }
}
