// =============================================================================
// AutorizacionRequerimientoRepository.cs
// CAPA DE ACCESO A DATOS — Repositorio de Requerimientos de Autorización
// =============================================================================
// Los requerimientos son solicitudes de información adicional que el auditor
// médico hace al prestador durante la revisión de una autorización.
//
// FLUJO TÍPICO:
//   1. Auditor crea un requerimiento (pide más documentación/info al prestador).
//      → Estado de la autorización cambia a "Con requerimiento".
//   2. Prestador responde el requerimiento con la información solicitada.
//      → Estado de la autorización vuelve a "En revisión".
//   3. El auditor retoma la revisión con la información completa.
//
// IMPORTANTE: Los cambios de estado de la autorización y la persistencia del
// requerimiento se realizan SIEMPRE en la misma transacción para garantizar
// la consistencia de los datos.
// =============================================================================

using Microsoft.EntityFrameworkCore;
using System.Data;
using SSI.API.Data;
using SSI.API.Interfaces;
using SSI.API.Models;

namespace SSI.API.Repositories
{
    public class AutorizacionRequerimientoRepository
        : IAutorizacionRequerimientoRepository
    {
        // DbContext inyectado por constructor (Inyección de Dependencias).
        private readonly SsiContext _context;

        public AutorizacionRequerimientoRepository(
            SsiContext context)
        {
            _context = context;
        }

        // =====================================================================
        // ObtenerPorAutorizacionAsync
        // Obtiene todos los requerimientos asociados a una autorización,
        // ordenados del más reciente al más antiguo.
        //
        // Usa CrearConsultaCompleta() para cargar las relaciones:
        //   - Autorización (con su prestador)
        //   - CIE-10 del requerimiento
        //   - Usuario que generó el requerimiento
        //   - Usuario que respondió el requerimiento
        //
        // AsNoTracking: consulta de solo lectura para el historial de requerimientos.
        // =====================================================================
        public async Task<
            List<AutorizacionRequerimiento>>
            ObtenerPorAutorizacionAsync(
                int idAutorizacion)
        {
            return await CrearConsultaCompleta()
                .AsNoTracking()
                // Filtra solo los requerimientos de la autorización indicada.
                .Where(ar =>
                    ar.IdAutorizacion ==
                    idAutorizacion)
                // Los más recientes primero.
                .OrderByDescending(ar =>
                    ar.FechaRequerimiento)
                .ToListAsync();
        }

        // =====================================================================
        // ObtenerPorIdAsync
        // Obtiene un requerimiento específico por su clave primaria.
        // Carga todas las relaciones (sin AsNoTracking porque puede ser
        // necesario modificarlo después).
        // =====================================================================
        public async Task<AutorizacionRequerimiento?>
            ObtenerPorIdAsync(int id)
        {
            return await CrearConsultaCompleta()
                .FirstOrDefaultAsync(ar =>
                    ar.IdAutorizacionRequerimiento ==
                    id);
        }

        // Carga una autorización con su prestador relacionado.
        // Se usa para verificar el estado antes de crear un requerimiento
        // y para obtener los datos del prestador al que se le notificará.
        public async Task<Autorizacion?>
            ObtenerAutorizacionAsync(
                int idAutorizacion)
        {
            return await _context.Autorizaciones
                .Include(a => a.Prestador)
                .FirstOrDefaultAsync(a =>
                    a.IdAutorizacion ==
                    idAutorizacion);
        }

        // Obtiene un usuario del sistema por su ID.
        // Se usa para registrar quién creó o respondió el requerimiento.
        public async Task<ApplicationUser?>
            ObtenerUsuarioAsync(
                string idUsuario)
        {
            return await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u =>
                    u.Id == idUsuario);
        }

        // Verifica que el diagnóstico CIE-10 referenciado en el requerimiento
        // esté activo en el catálogo del sistema.
        public async Task<Cie10?>
            ObtenerCie10ActivoAsync(
                int idCie10)
        {
            return await _context.Cie10
                .AsNoTracking()
                .FirstOrDefaultAsync(c =>
                    c.IdCie10 ==
                    idCie10 &&
                    c.EsActivo);
        }

        // =====================================================================
        // CrearRequerimientoYActualizarAutorizacionAsync
        // OPERACIÓN ATÓMICA: guarda el nuevo requerimiento Y cambia el estado
        // de la autorización en la MISMA transacción.
        //
        // Usa nivel SERIALIZABLE para máximo aislamiento.
        //
        // ¿Por qué en la misma transacción?
        // Si se guardara el requerimiento pero fallara el cambio de estado
        // (o viceversa), la autorización quedaría en estado inconsistente:
        // habría un requerimiento sin que la autorización lo refleje.
        //
        // Después de esta operación, el estado de la autorización será
        // "Con requerimiento" (definido en la capa de servicio).
        // =====================================================================
        public async Task<AutorizacionRequerimiento>
            CrearRequerimientoYActualizarAutorizacionAsync(
                AutorizacionRequerimiento requerimiento,
                Autorizacion autorizacion)
        {
            // Transacción explícita para garantizar atomicidad.
            await using var transaccion =
                await _context.Database
                    .BeginTransactionAsync(
                        IsolationLevel.Serializable);

            try
            {
                // INSERT del nuevo requerimiento.
                _context
                    .AutorizacionesRequerimientos
                    .Add(requerimiento);

                // UPDATE del estado de la autorización (ej: → "Con requerimiento").
                _context.Autorizaciones
                    .Update(autorizacion);

                // Ejecuta ambas operaciones en la BD (dentro de la transacción).
                await _context
                    .SaveChangesAsync();

                // Confirma la transacción → ambos cambios quedan persistidos.
                await transaccion
                    .CommitAsync();

                return requerimiento;
            }
            catch
            {
                // Si algo falla, se revierten ambos cambios.
                await transaccion
                    .RollbackAsync();

                throw;
            }
        }

        // =====================================================================
        // ResponderRequerimientoYActualizarAutorizacionAsync
        // OPERACIÓN ATÓMICA: guarda la respuesta del prestador al requerimiento
        // Y devuelve la autorización al estado "En revisión" (o equivalente).
        //
        // Mismo principio de transacción que el método anterior:
        // la respuesta y el cambio de estado deben ocurrir juntos o ninguno.
        //
        // Flujo: Prestador completa la información → respuesta guardada →
        //        autorización vuelve a estado "En revisión" para que el auditor
        //        continúe la evaluación con la información completa.
        // =====================================================================
        public async Task<AutorizacionRequerimiento>
            ResponderRequerimientoYActualizarAutorizacionAsync(
                AutorizacionRequerimiento requerimiento,
                Autorizacion autorizacion)
        {
            // Transacción serializable para garantizar consistencia.
            await using var transaccion =
                await _context.Database
                    .BeginTransactionAsync(
                        IsolationLevel.Serializable);

            try
            {
                // UPDATE del requerimiento con la respuesta del prestador.
                _context
                    .AutorizacionesRequerimientos
                    .Update(requerimiento);

                // UPDATE de la autorización (ej: estado → "En revisión").
                _context.Autorizaciones
                    .Update(autorizacion);

                // Persiste ambos cambios en la BD.
                await _context
                    .SaveChangesAsync();

                // Confirma la transacción.
                await transaccion
                    .CommitAsync();

                return requerimiento;
            }
            catch
            {
                // Revierte si cualquiera de los dos UPDATE falla.
                await transaccion
                    .RollbackAsync();

                throw;
            }
        }

        // =====================================================================
        // CrearConsultaCompleta (método privado auxiliar)
        // Construye la consulta base con todos los Include necesarios para
        // cargar un requerimiento completo con sus relaciones.
        //
        // ThenInclude: carga una relación de segundo nivel (relación de relación):
        //   - Autorizacion.Prestador → para saber quién debe responder
        // Include simples: entidades directamente relacionadas al requerimiento.
        // =====================================================================
        private IQueryable<
            AutorizacionRequerimiento>
            CrearConsultaCompleta()
        {
            return _context
                .AutorizacionesRequerimientos
                // Carga la autorización padre y, dentro de ella, el prestador.
                .Include(ar =>
                    ar.Autorizacion)
                .ThenInclude(a =>
                    a.Prestador)
                // Diagnóstico CIE-10 del requerimiento.
                .Include(ar =>
                    ar.Cie10)
                // Usuario auditor que generó el requerimiento.
                .Include(ar =>
                    ar.UsuarioRequirente)
                // Usuario que respondió el requerimiento (puede ser null si no fue respondido aún).
                .Include(ar =>
                    ar.UsuarioRespondedor);
        }
    }
}
