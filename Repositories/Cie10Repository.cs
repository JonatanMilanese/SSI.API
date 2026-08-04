// =============================================================================
// Cie10Repository.cs
// CAPA DE ACCESO A DATOS — Repositorio de Diagnósticos CIE-10
// =============================================================================
// CIE-10 es la Clasificación Internacional de Enfermedades, décima revisión.
// Es el estándar mundial para codificar diagnósticos médicos.
// Ejemplo: "J18.9" = Neumonía no especificada, "I10" = Hipertensión esencial.
//
// En el sistema SSI, cada autorización médica lleva un código CIE-10 que
// justifica médicamente la prestación solicitada. Los requerimientos de
// información adicional también pueden referenciar un diagnóstico CIE-10.
//
// La búsqueda por Capitulo permite filtrar por grupos de enfermedades
// (ej: Enfermedades del aparato circulatorio, Neoplasias, etc.).
// =============================================================================

using Microsoft.EntityFrameworkCore;
using SSI.API.Data;
using SSI.API.Interfaces;
using SSI.API.Models;

namespace SSI.API.Repositories
{
    public class Cie10Repository : ICie10Repository
    {
        // DbContext inyectado por constructor.
        private readonly SsiContext _context;

        public Cie10Repository(SsiContext context)
        {
            _context = context;
        }

        // =====================================================================
        // ObtenerPaginadoAsync
        // Lista diagnósticos CIE-10 con búsqueda y paginación.
        // Se puede buscar por código (ej: "J18"), descripción del diagnóstico
        // o capítulo de la clasificación.
        // Capitulo es nullable → se protege con != null antes del Contains().
        // =====================================================================
        public async Task<
            (List<Cie10> Items, int TotalRegistros)>
            ObtenerPaginadoAsync(
                int pagina,
                int tamanioPagina,
                string? buscar,
                bool incluirInactivos)
        {
            var query = _context.Cie10
                .AsNoTracking()
                .AsQueryable();

            // Solo diagnósticos activos si no se piden inactivos.
            if (!incluirInactivos)
            {
                query = query.Where(c => c.EsActivo);
            }

            // Búsqueda por código, descripción o capítulo.
            if (!string.IsNullOrWhiteSpace(buscar))
            {
                var texto = buscar.Trim();

                query = query.Where(c =>
                    c.Codigo.Contains(texto) ||
                    c.Descripcion.Contains(texto) ||
                    // Capitulo puede ser null en algunos registros.
                    (c.Capitulo != null &&
                     c.Capitulo.Contains(texto)));
            }

            var totalRegistros =
                await query.CountAsync();

            // Ordenado por código CIE-10 (orden alfanumérico estándar).
            var items = await query
                .OrderBy(c => c.Codigo)
                .Skip((pagina - 1) * tamanioPagina)
                .Take(tamanioPagina)
                .ToListAsync();

            return (items, totalRegistros);
        }

        // Obtiene un diagnóstico CIE-10 por su clave primaria.
        public async Task<Cie10?> ObtenerPorIdAsync(
            int id)
        {
            return await _context.Cie10
                .FirstOrDefaultAsync(
                    c => c.IdCie10 == id);
        }

        // Valida que no haya dos diagnósticos con el mismo código.
        public async Task<bool> ExisteCodigoAsync(
            string codigo,
            int? excluirId = null)
        {
            var codigoNormalizado = codigo.Trim();

            return await _context.Cie10.AnyAsync(c =>
                c.Codigo == codigoNormalizado &&
                (!excluirId.HasValue ||
                 c.IdCie10 != excluirId.Value));
        }

        // Inserta un nuevo diagnóstico CIE-10 en el catálogo.
        public async Task<Cie10> CrearAsync(
            Cie10 cie10)
        {
            _context.Cie10.Add(cie10);

            await _context.SaveChangesAsync();

            return cie10;
        }

        // Actualiza un diagnóstico CIE-10 existente.
        public async Task ActualizarAsync(
            Cie10 cie10)
        {
            _context.Cie10.Update(cie10);

            await _context.SaveChangesAsync();
        }

        // =====================================================================
        // BajaLogicaAsync
        // BAJA LÓGICA: desactiva el diagnóstico CIE-10.
        // Un código desactivado no puede usarse en nuevas autorizaciones,
        // pero las autorizaciones ya emitidas con ese código quedan intactas.
        // No tiene FechaBaja en el modelo, solo EsActivo.
        // =====================================================================
        public async Task BajaLogicaAsync(
            Cie10 cie10)
        {
            // Desactiva el código CIE-10 del catálogo.
            cie10.EsActivo = false;

            await _context.SaveChangesAsync();
        }
    }
}
