// =============================================================================
// PrestadorRepository.cs
// CAPA DE ACCESO A DATOS — Repositorio de Prestadores
// =============================================================================
// Gestiona las operaciones de base de datos para los prestadores médicos:
// médicos, especialistas, clínicas, laboratorios, etc.
// Son quienes solicitan autorizaciones de prestaciones para los afiliados.
//
// Al igual que AfiliadoRepository, usa BAJA LÓGICA (soft delete):
// los prestadores nunca se eliminan físicamente de la BD.
// =============================================================================

using Microsoft.EntityFrameworkCore;
using SSI.API.Data;
using SSI.API.Interfaces;
using SSI.API.Models;

namespace SSI.API.Repositories
{
    public class PrestadorRepository : IPrestadorRepository
    {
        // DbContext inyectado por constructor (Inyección de Dependencias).
        private readonly SsiContext _context;

        public PrestadorRepository(SsiContext context)
        {
            _context = context;
        }

        // =====================================================================
        // ObtenerPaginadoAsync
        // Lista prestadores con búsqueda multi-campo y paginación.
        //
        // Se puede buscar por: código interno, nombre, CUIT, matrícula,
        // especialidad principal, email y localidad.
        // Si incluirInactivos = false, solo devuelve prestadores activos.
        // =====================================================================
        public async Task<(List<Prestador> Items, int TotalRegistros)>
            ObtenerPaginadoAsync(
                int pagina,
                int tamanioPagina,
                string? buscar,
                bool incluirInactivos)
        {
            // AsNoTracking: consulta de solo lectura, sin rastreo de cambios.
            var query = _context.Prestadores
                .AsNoTracking()
                .AsQueryable();

            // Filtra solo los activos si no se piden los inactivos.
            // En SQL: WHERE EsActivo = 1
            if (!incluirInactivos)
            {
                query = query.Where(p => p.EsActivo);
            }

            // Búsqueda de texto libre en los campos más relevantes del prestador.
            // Localidad se protege contra null antes del Contains().
            if (!string.IsNullOrWhiteSpace(buscar))
            {
                var texto = buscar.Trim();

                query = query.Where(p =>
                    p.Codigo.Contains(texto) ||
                    p.Nombre.Contains(texto) ||
                    p.Cuit.Contains(texto) ||
                    p.Matricula.Contains(texto) ||
                    p.EspecialidadPrincipal.Contains(texto) ||
                    p.Email.Contains(texto) ||
                    (p.Localidad != null &&
                     p.Localidad.Contains(texto)));
            }

            // Count ANTES de la paginación para conocer el total de resultados.
            var totalRegistros = await query.CountAsync();

            // Ordenado por código de prestador.
            // Skip/Take implementan OFFSET/FETCH de SQL para la paginación.
            var items = await query
                .OrderBy(p => p.Codigo)
                .Skip((pagina - 1) * tamanioPagina)
                .Take(tamanioPagina)
                .ToListAsync();

            return (items, totalRegistros);
        }

        // =====================================================================
        // ObtenerPorIdAsync
        // Busca un prestador por su clave primaria.
        // No usa AsNoTracking para permitir modificaciones posteriores.
        // Retorna null si no encuentra el registro.
        // =====================================================================
        public async Task<Prestador?> ObtenerPorIdAsync(int id)
        {
            return await _context.Prestadores
                .FirstOrDefaultAsync(
                    p => p.IdPrestador == id);
        }

        // =====================================================================
        // ExisteCodigoAsync
        // Valida unicidad del código antes de crear o actualizar un prestador.
        // excluirId permite editar el propio registro sin falso positivo.
        // AnyAsync es más eficiente que cargar la entidad completa.
        // =====================================================================
        public async Task<bool> ExisteCodigoAsync(
            string codigo,
            int? excluirId = null)
        {
            var codigoNormalizado = codigo.Trim();

            return await _context.Prestadores.AnyAsync(p =>
                p.Codigo == codigoNormalizado &&
                (!excluirId.HasValue ||
                 p.IdPrestador != excluirId.Value));
        }

        // =====================================================================
        // CrearAsync
        // Inserta un nuevo prestador en la BD.
        // Add() + SaveChangesAsync() ejecutan el INSERT y retornan
        // el prestador con el ID asignado por la base de datos.
        // =====================================================================
        public async Task<Prestador> CrearAsync(
            Prestador prestador)
        {
            _context.Prestadores.Add(prestador);

            await _context.SaveChangesAsync();

            return prestador;
        }

        // =====================================================================
        // ActualizarAsync
        // Persiste cambios en un prestador existente.
        // Update() marca todos los campos para UPDATE en la BD.
        // =====================================================================
        public async Task ActualizarAsync(
            Prestador prestador)
        {
            _context.Prestadores.Update(prestador);

            await _context.SaveChangesAsync();
        }

        // =====================================================================
        // BajaLogicaAsync
        // BAJA LÓGICA: no elimina el prestador, solo lo desactiva.
        // - EsActivo = false: deja de aparecer en búsquedas normales y no puede
        //   recibir nuevas autorizaciones.
        // - FechaBaja: se registra la fecha de baja usando ??= (solo si era null).
        //
        // Importante: las autorizaciones históricas del prestador quedan intactas.
        // =====================================================================
        public async Task BajaLogicaAsync(
            Prestador prestador)
        {
            // Marca el prestador como inactivo (baja lógica).
            prestador.EsActivo = false;

            // Registra la fecha de baja si no tenía una asignada previamente.
            prestador.FechaBaja ??= DateTime.Today;

            await _context.SaveChangesAsync();
        }
    }
}
