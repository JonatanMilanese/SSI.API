// =============================================================================
// AfiliadoRepository.cs
// CAPA DE ACCESO A DATOS — Repositorio de Afiliados
// =============================================================================
// Gestiona todas las operaciones de base de datos relacionadas con los
// afiliados (beneficiarios del sistema de salud).
// Implementa IAfiliadoRepository siguiendo el patrón Repository.
//
// IMPORTANTE: Este sistema utiliza BAJA LÓGICA (soft delete), es decir, los
// afiliados NUNCA se eliminan físicamente de la BD. En cambio, se marca
// EsActivo = false y se registra la FechaBaja. Esto preserva el historial
// de autorizaciones y auditoría médica.
// =============================================================================

using Microsoft.EntityFrameworkCore;
using SSI.API.Data;
using SSI.API.Interfaces;
using SSI.API.Models;

namespace SSI.API.Repositories
{
    public class AfiliadoRepository : IAfiliadoRepository
    {
        // DbContext inyectado por constructor (patrón IoC/DI).
        private readonly SsiContext _context;

        public AfiliadoRepository(SsiContext context)
        {
            _context = context;
        }

        // =====================================================================
        // ObtenerPaginadoAsync
        // Lista afiliados con búsqueda de texto libre y paginación.
        //
        // Parámetros:
        //   - pagina: número de página (base 1, no base 0)
        //   - tamanioPagina: cantidad de registros por página
        //   - buscar: texto a buscar en múltiples campos (puede ser null)
        //   - incluirInactivos: si false, solo devuelve afiliados con EsActivo=true
        //
        // Retorna una tupla con la lista paginada y el total de registros.
        // =====================================================================
        public async Task<(List<Afiliado> Items, int TotalRegistros)>
            ObtenerPaginadoAsync(
                int pagina,
                int tamanioPagina,
                string? buscar,
                bool incluirInactivos)
        {
            // AsNoTracking() mejora el rendimiento en consultas de solo lectura:
            // EF Core no creará snapshots de los objetos para detectar cambios.
            var query = _context.Afiliados
                .AsNoTracking()
                .AsQueryable();

            // Si no se piden inactivos, filtramos solo los afiliados activos.
            // En SQL: WHERE EsActivo = 1
            if (!incluirInactivos)
            {
                query = query.Where(a => a.EsActivo);
            }

            // Búsqueda de texto libre en múltiples columnas.
            // Contains() se traduce a LIKE '%texto%' en SQL.
            // Se busca por número de afiliado, documento, apellido, nombre,
            // tipo de documento y localidad.
            if (!string.IsNullOrWhiteSpace(buscar))
            {
                var texto = buscar.Trim();

                query = query.Where(a =>
                    a.NumeroAfiliado.Contains(texto) ||
                    a.NroDocumento.Contains(texto) ||
                    a.Apellido.Contains(texto) ||
                    a.Nombre.Contains(texto) ||
                    a.TipoDocumento.Contains(texto) ||
                    // Localidad puede ser null, se protege con verificación
                    (a.Localidad != null &&
                     a.Localidad.Contains(texto)));
            }

            // Se cuenta el total ANTES de paginar para informar al frontend.
            var totalRegistros = await query.CountAsync();

            // Ordenamiento alfabético por apellido y nombre.
            // Skip/Take implementan la paginación:
            //   - Skip: omite los registros de las páginas anteriores
            //   - Take: toma solo los de la página actual
            // En SQL: ORDER BY Apellido, Nombre OFFSET x ROWS FETCH NEXT y ROWS ONLY
            var items = await query
                .OrderBy(a => a.Apellido)
                .ThenBy(a => a.Nombre)
                .Skip((pagina - 1) * tamanioPagina)
                .Take(tamanioPagina)
                .ToListAsync();

            return (items, totalRegistros);
        }

        // =====================================================================
        // ObtenerPorIdAsync
        // Busca un afiliado por su clave primaria.
        // NO usa AsNoTracking porque el llamador puede necesitar modificar
        // la entidad y que EF Core detecte los cambios automáticamente.
        // FirstOrDefaultAsync devuelve null si no existe el afiliado.
        // =====================================================================
        public async Task<Afiliado?> ObtenerPorIdAsync(int id)
        {
            return await _context.Afiliados
                .FirstOrDefaultAsync(
                    a => a.IdAfiliado == id);
        }

        // =====================================================================
        // ExisteNumeroAfiliadoAsync
        // Verifica si ya existe un afiliado con ese número (para evitar
        // duplicados al crear o actualizar).
        //
        // excluirId: cuando se está EDITANDO un afiliado existente, se excluye
        // su propio ID de la búsqueda para no dar falso positivo.
        // AnyAsync → SELECT COUNT(*) > 0 → más eficiente que cargar la entidad.
        // =====================================================================
        public async Task<bool> ExisteNumeroAfiliadoAsync(
            string numeroAfiliado,
            int? excluirId = null)
        {
            var numeroNormalizado = numeroAfiliado.Trim();

            return await _context.Afiliados.AnyAsync(a =>
                a.NumeroAfiliado == numeroNormalizado &&
                // Si se excluye un ID, no cuenta ese registro.
                (!excluirId.HasValue ||
                 a.IdAfiliado != excluirId.Value));
        }

        // =====================================================================
        // CrearAsync
        // Agrega un nuevo afiliado a la base de datos.
        // Add() registra la entidad en el contexto como "pendiente de inserción".
        // SaveChangesAsync() ejecuta el INSERT y la BD asigna el ID autogenerado.
        // Retorna el afiliado con el ID ya poblado.
        // =====================================================================
        public async Task<Afiliado> CrearAsync(
            Afiliado afiliado)
        {
            _context.Afiliados.Add(afiliado);

            await _context.SaveChangesAsync();

            return afiliado;
        }

        // =====================================================================
        // ActualizarAsync
        // Persiste los cambios de un afiliado existente.
        // Update() marca todos los campos de la entidad como modificados.
        // SaveChangesAsync() ejecuta el UPDATE completo en la BD.
        // =====================================================================
        public async Task ActualizarAsync(
            Afiliado afiliado)
        {
            _context.Afiliados.Update(afiliado);

            await _context.SaveChangesAsync();
        }

        // =====================================================================
        // BajaLogicaAsync
        // BAJA LÓGICA (soft delete): en lugar de hacer DELETE, se marca el
        // registro como inactivo. Esto preserva toda la historia del afiliado.
        //
        // EsActivo = false → el afiliado ya no aparece en búsquedas normales.
        // FechaBaja: usa el operador ??= (null-coalescing assignment):
        //   - Si FechaBaja ya tiene valor (raro pero posible), lo conserva.
        //   - Si es null, lo asigna a la fecha de hoy.
        //
        // No necesita Update() explícito porque la entidad ya está siendo
        // tracked por EF Core (fue cargada previamente desde el contexto).
        // =====================================================================
        public async Task BajaLogicaAsync(
            Afiliado afiliado)
        {
            // Se marca como inactivo (baja lógica, no borrado físico).
            afiliado.EsActivo = false;

            // Se registra la fecha de baja solo si no tenía una previa.
            afiliado.FechaBaja ??= DateTime.Today;

            // SaveChangesAsync detecta que EsActivo y FechaBaja cambiaron
            // y ejecuta el UPDATE correspondiente.
            await _context.SaveChangesAsync();
        }
    }
}
