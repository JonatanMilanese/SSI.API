// =============================================================================
// PrestacionRepository.cs
// CAPA DE ACCESO A DATOS — Repositorio de Prestaciones Médicas
// =============================================================================
// Gestiona el catálogo de prestaciones (procedimientos, estudios, cirugías,
// medicamentos, etc.) que el sistema puede autorizar.
//
// CAMPOS CLAVE PARA LAS REGLAS DE NEGOCIO (consultados desde el Service):
//   - TopeAnual: cantidad máxima de veces que un afiliado puede recibir
//     esta prestación en un año calendario. Null = sin límite.
//   - EsPorPresupuesto: indica si la prestación requiere presentar un
//     presupuesto (valor económico) antes de ser autorizada.
//
// Estos campos no se filtran en este repositorio, pero son leídos por los
// servicios de negocio para aplicar las reglas de autorización.
// =============================================================================

using Microsoft.EntityFrameworkCore;
using SSI.API.Data;
using SSI.API.Interfaces;
using SSI.API.Models;

namespace SSI.API.Repositories
{
    public class PrestacionRepository : IPrestacionRepository
    {
        // DbContext inyectado por constructor (Inyección de Dependencias).
        private readonly SsiContext _context;

        public PrestacionRepository(SsiContext context)
        {
            _context = context;
        }

        // =====================================================================
        // ObtenerPaginadoAsync
        // Lista las prestaciones del catálogo con búsqueda y paginación.
        //
        // Se puede buscar por código (ej: "0301001"), descripción ("Consulta
        // cardiológica") o tipo de prestación (ej: "Consulta", "Cirugía").
        //
        // NOTA SOBRE EsPorPresupuesto y TopeAnual: estos campos no son
        // criterios de búsqueda aquí, pero sí son devueltos en cada objeto
        // Prestacion y los servicios los usan para decidir si necesitan
        // presupuesto o si se superó el tope anual.
        // =====================================================================
        public async Task<(List<Prestacion> Items, int TotalRegistros)>
            ObtenerPaginadoAsync(
                int pagina,
                int tamanioPagina,
                string? buscar,
                bool incluirInactivas)
        {
            // AsNoTracking: lista de solo lectura, sin rastreo de cambios.
            var query = _context.Prestaciones
                .AsNoTracking()
                .AsQueryable();

            // Si no se incluyen inactivas, filtra solo las prestaciones activas.
            // Las prestaciones inactivas no pueden ser autorizadas.
            if (!incluirInactivas)
            {
                query = query.Where(p => p.EsActivo);
            }

            // Búsqueda por código, descripción o tipo de prestación.
            // Útil para que el usuario encuentre rápidamente la prestación.
            if (!string.IsNullOrWhiteSpace(buscar))
            {
                var texto = buscar.Trim();

                query = query.Where(p =>
                    p.Codigo.Contains(texto) ||
                    p.Descripcion.Contains(texto) ||
                    p.Tipo.Contains(texto));
            }

            // Total de registros para calcular el número de páginas en el frontend.
            var totalRegistros = await query.CountAsync();

            // Ordenado por código para presentación consistente.
            // Paginación con Skip/Take (OFFSET/FETCH en SQL).
            var items = await query
                .OrderBy(p => p.Codigo)
                .Skip((pagina - 1) * tamanioPagina)
                .Take(tamanioPagina)
                .ToListAsync();

            return (items, totalRegistros);
        }

        // =====================================================================
        // ObtenerPorIdAsync
        // Obtiene una prestación por su clave primaria.
        // El objeto retornado incluye TopeAnual y EsPorPresupuesto, que son
        // leídos por el servicio de autorizaciones para aplicar reglas de negocio:
        //   - Si TopeAnual tiene valor, se compara con ObtenerUsoAnualAsync()
        //     para verificar que no se supere el límite.
        //   - Si EsPorPresupuesto = true, la solicitud debe incluir un monto.
        // =====================================================================
        public async Task<Prestacion?> ObtenerPorIdAsync(int id)
        {
            return await _context.Prestaciones
                .FirstOrDefaultAsync(p => p.IdPrestacion == id);
        }

        // =====================================================================
        // ExisteCodigoAsync
        // Valida que el código de prestación sea único antes de crear o editar.
        // excluirId evita falso positivo al editar la propia prestación.
        // =====================================================================
        public async Task<bool> ExisteCodigoAsync(
            string codigo,
            int? excluirId = null)
        {
            var codigoNormalizado = codigo.Trim();

            return await _context.Prestaciones.AnyAsync(p =>
                p.Codigo == codigoNormalizado &&
                (!excluirId.HasValue ||
                 p.IdPrestacion != excluirId.Value));
        }

        // =====================================================================
        // CrearAsync
        // Inserta una nueva prestación en el catálogo.
        // Después de SaveChangesAsync(), la BD asigna el ID autogenerado.
        // =====================================================================
        public async Task<Prestacion> CrearAsync(
            Prestacion prestacion)
        {
            _context.Prestaciones.Add(prestacion);

            await _context.SaveChangesAsync();

            return prestacion;
        }

        // =====================================================================
        // ActualizarAsync
        // Actualiza todos los campos de una prestación existente.
        // Si se modifica TopeAnual o EsPorPresupuesto aquí, las próximas
        // solicitudes de autorización respetarán los nuevos valores.
        // =====================================================================
        public async Task ActualizarAsync(
            Prestacion prestacion)
        {
            _context.Prestaciones.Update(prestacion);

            await _context.SaveChangesAsync();
        }

        // =====================================================================
        // BajaLogicaAsync
        // BAJA LÓGICA: desactiva la prestación sin eliminarla.
        // Una prestación inactiva no puede ser seleccionada en nuevas
        // autorizaciones, pero las autorizaciones históricas quedan intactas.
        //
        // A diferencia de Afiliado y Prestador, aquí no se registra FechaBaja
        // porque la prestación no tiene ese campo en el modelo.
        // =====================================================================
        public async Task BajaLogicaAsync(
            Prestacion prestacion)
        {
            // Solo se cambia el flag de activo; no hay campo FechaBaja en Prestacion.
            prestacion.EsActivo = false;

            // EF Core detecta el cambio en EsActivo y ejecuta el UPDATE.
            await _context.SaveChangesAsync();
        }
    }
}
