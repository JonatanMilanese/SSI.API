// =============================================================================
// AutorizacionRepository.cs
// CAPA DE ACCESO A DATOS — Repositorio de Autorizaciones
// =============================================================================
// Este repositorio es el punto central del sistema SSI. Toda operación que
// necesite leer o escribir autorizaciones médicas en la base de datos pasa
// por aquí. Implementa la interfaz IAutorizacionRepository, lo que permite
// que la capa de servicio dependa de una abstracción (principio de inversión
// de dependencias - DIP de SOLID).
//
// Tecnología: Entity Framework Core (EF Core) con patrón Repository.
// El DbContext SsiContext encapsula la sesión con la base de datos.
// Todas las operaciones son asíncronas (async/await) para no bloquear
// el hilo del servidor mientras espera respuestas de la BD.
// =============================================================================

using Microsoft.EntityFrameworkCore;
using System.Data;
using SSI.API.Data;
using SSI.API.Interfaces;
using SSI.API.Models;

namespace SSI.API.Repositories
{
    public class AutorizacionRepository
        : IAutorizacionRepository
    {
        // El DbContext es el puente entre la aplicación y la base de datos.
        // Se inyecta por constructor (Inyección de Dependencias - IoC).
        // readonly garantiza que no pueda ser reasignado accidentalmente.
        private readonly SsiContext _context;

        public AutorizacionRepository(
            SsiContext context)
        {
            _context = context;
        }

        // =====================================================================
        // ObtenerPaginadoAsync
        // Equivale a: SELECT ... FROM Autorizaciones JOIN ... WHERE ... ORDER BY ...
        //             OFFSET (pagina-1)*tamanioPagina ROWS FETCH NEXT tamanioPagina ROWS ONLY
        //
        // Retorna una tupla con:
        //   - Items: la página actual de autorizaciones (lista de objetos)
        //   - TotalRegistros: el total de filas que coinciden (para calcular
        //     cuántas páginas hay en el frontend)
        //
        // Los parámetros de filtro son OPCIONALES (nullable): si no se
        // informan, el filtro correspondiente no se aplica (composición dinámica
        // de la consulta LINQ = SQL dinámico generado por EF Core).
        // =====================================================================
        public async Task<(
            List<Autorizacion> Items,
            int TotalRegistros)>
            ObtenerPaginadoAsync(
                int pagina,
                int tamanioPagina,
                string? buscar,
                string? estado,
                int? idAfiliado,
                int? idPrestador)
        {
            // CrearConsultaCompleta() devuelve un IQueryable con todos los Include
            // (JOINs). AsNoTracking() le dice a EF Core que NO rastree los objetos
            // en memoria para cambios, lo que mejora el rendimiento en consultas
            // de sólo lectura (no necesitamos guardar cambios de esta lista).
            var query =
                CrearConsultaCompleta()
                    .AsNoTracking();

            // Filtro por afiliado: sólo se agrega al WHERE si se recibió un valor.
            // HasValue verifica que el int? no sea null.
            if (idAfiliado.HasValue)
            {
                query = query.Where(a =>
                    a.IdAfiliado ==
                    idAfiliado.Value);
            }

            // Filtro por prestador: ídem al anterior.
            if (idPrestador.HasValue)
            {
                query = query.Where(a =>
                    a.IdPrestador ==
                    idPrestador.Value);
            }

            // Filtro por estado: "Pendiente", "Autorizada", "Rechazada", etc.
            // IsNullOrWhiteSpace protege contra strings vacíos o con espacios.
            if (!string.IsNullOrWhiteSpace(
                estado))
            {
                var estadoBuscado =
                    estado.Trim();

                query = query.Where(a =>
                    a.Estado ==
                    estadoBuscado);
            }

            // Búsqueda de texto libre: se busca el texto en múltiples campos
            // de la autorización y de sus entidades relacionadas (afiliado,
            // prestador, prestación). En SQL esto se traduce a múltiples
            // condiciones OR dentro del WHERE, gracias a los JOINs implícitos
            // en los Include() de CrearConsultaCompleta().
            if (!string.IsNullOrWhiteSpace(
                buscar))
            {
                var texto =
                    buscar.Trim();

                query = query.Where(a =>
                    a.NumeroSolicitud
                        .Contains(texto) ||

                    a.NumeroAutorizacion
                        .Contains(texto) ||

                    a.Afiliado
                        .NumeroAfiliado
                        .Contains(texto) ||

                    a.Afiliado
                        .Apellido
                        .Contains(texto) ||

                    a.Afiliado
                        .Nombre
                        .Contains(texto) ||

                    a.Prestador
                        .Codigo
                        .Contains(texto) ||

                    a.Prestador
                        .Nombre
                        .Contains(texto) ||

                    a.Prestacion
                        .Codigo
                        .Contains(texto) ||

                    a.Prestacion
                        .Descripcion
                        .Contains(texto));
            }

            // Se cuenta el total ANTES de paginar para retornarlo al frontend.
            // CountAsync() ejecuta un SELECT COUNT(*) con todos los filtros aplicados.
            var totalRegistros =
                await query.CountAsync();

            // Ordenamiento y paginación:
            // - Las urgentes aparecen primero (OrderByDescending: true > false).
            // - Luego las más recientes (FechaSolicitud DESC).
            // - Como desempate final, se usa el ID (IdAutorizacion DESC).
            // - Skip() omite los registros de páginas anteriores (OFFSET en SQL).
            // - Take() limita al tamaño de página (FETCH NEXT N ROWS en SQL).
            var items =
                await query
                    .OrderByDescending(
                        a => a.EsUrgente)
                    .ThenByDescending(
                        a => a.FechaSolicitud)
                    .ThenByDescending(
                        a => a.IdAutorizacion)
                    .Skip(
                        (pagina - 1) *
                        tamanioPagina)
                    .Take(tamanioPagina)
                    .ToListAsync();

            // Se retorna la tupla con ambos valores.
            return (
                items,
                totalRegistros);
        }

        // =====================================================================
        // ObtenerPorIdAsync
        // Carga una autorización completa con TODAS sus relaciones.
        // Usa el mismo método auxiliar CrearConsultaCompleta() para garantizar
        // que siempre se carguen los mismos Include (afiliado, prestador,
        // prestación, institución, CIE-10, planes, usuarios).
        // FirstOrDefaultAsync devuelve null si no existe el registro.
        // =====================================================================
        public async Task<Autorizacion?>
            ObtenerPorIdAsync(int id)
        {
            return await
                CrearConsultaCompleta()
                    .FirstOrDefaultAsync(a =>
                        a.IdAutorizacion ==
                        id);
        }

        // Obtiene un usuario del sistema (ApplicationUser de ASP.NET Identity)
        // por su ID (string GUID). Se usa para registrar quién realizó
        // una acción sobre una autorización.
        public async Task<ApplicationUser?>
            ObtenerUsuarioAsync(
                string idUsuario)
        {
            return await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u =>
                    u.Id == idUsuario);
        }

        // Verifica que el afiliado exista y esté activo (EsActivo = true).
        // Si el afiliado está dado de baja, no se puede crear una autorización.
        public async Task<Afiliado?>
            ObtenerAfiliadoActivoAsync(
                int idAfiliado)
        {
            return await _context.Afiliados
                .AsNoTracking()
                .FirstOrDefaultAsync(a =>
                    a.IdAfiliado ==
                    idAfiliado &&
                    a.EsActivo);
        }

        // Verifica que el prestador exista y esté activo.
        // Solo prestadores habilitados pueden realizar prestaciones.
        public async Task<Prestador?>
            ObtenerPrestadorActivoAsync(
                int idPrestador)
        {
            return await _context.Prestadores
                .AsNoTracking()
                .FirstOrDefaultAsync(p =>
                    p.IdPrestador ==
                    idPrestador &&
                    p.EsActivo);
        }

        // Verifica que la institución (clínica, sanatorio, etc.) esté activa.
        public async Task<Institucion?>
            ObtenerInstitucionActivaAsync(
                int idInstitucion)
        {
            return await _context.Instituciones
                .AsNoTracking()
                .FirstOrDefaultAsync(i =>
                    i.IdInstitucion ==
                    idInstitucion &&
                    i.EsActivo);
        }

        // Verifica que el diagnóstico CIE-10 (Clasificación Internacional
        // de Enfermedades) esté activo en el catálogo del sistema.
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
        // ObtenerPlanMasBeneficiosoAsync
        // REGLA DE NEGOCIO CLAVE: Dado un afiliado y una fecha, obtiene el
        // plan de cobertura más conveniente para él, entendiendo "conveniente"
        // como el que tiene MENOR porcentaje de coseguro (lo que el afiliado
        // debe pagar de su bolsillo).
        //
        // Condiciones que debe cumplir el plan para ser considerado:
        //   1. Estar asignado al afiliado (tabla AfiliadosPlan).
        //   2. La relación afiliado-plan debe estar activa (EsActivo = true).
        //   3. El plan mismo debe estar activo.
        //   4. La fecha de alta de la relación debe ser <= fecha de consulta.
        //   5. Si tiene fecha de baja, debe ser >= fecha de consulta.
        //   6. Si el plan tiene FechaVigenciaDesde, debe ser <= fecha consulta.
        //   7. Si el plan tiene FechaVigenciaHasta, debe ser >= fecha consulta.
        //
        // OrderBy(PorcentajeCoseguroAfiliado ASC) → el primero es el de menor
        // coseguro, es decir, el más beneficioso para el afiliado.
        // =====================================================================
        public async Task<AfiliadoPlan?>
            ObtenerPlanMasBeneficiosoAsync(
                int idAfiliado,
                DateTime fecha)
        {
            // Solo se usa la parte de fecha (sin hora) para las comparaciones.
            var fechaConsulta =
                fecha.Date;

            return await _context
                .AfiliadosPlanes
                .AsNoTracking()
                // Include carga la entidad Plan relacionada (equivale a un JOIN).
                .Include(ap => ap.Plan)
                .Where(ap =>
                    // La relación debe ser del afiliado solicitado.
                    ap.IdAfiliado ==
                        idAfiliado &&

                    // La relación afiliado-plan debe estar vigente.
                    ap.EsActivo &&

                    // El plan en sí también debe estar activo.
                    ap.Plan.EsActivo &&

                    // El afiliado ya debe haber dado de alta el plan a esa fecha.
                    ap.FechaAlta.Date <=
                        fechaConsulta &&

                    // Si el plan tiene fecha de baja, no debe haber vencido aún.
                    (!ap.FechaBaja.HasValue ||
                     ap.FechaBaja.Value.Date >=
                        fechaConsulta) &&

                    // Si el plan tiene fecha de inicio de vigencia, ya debe haber comenzado.
                    (!ap.Plan
                        .FechaVigenciaDesde
                        .HasValue ||
                     ap.Plan
                        .FechaVigenciaDesde
                        .Value.Date <=
                        fechaConsulta) &&

                    // Si el plan tiene fecha de fin de vigencia, no debe haber expirado.
                    (!ap.Plan
                        .FechaVigenciaHasta
                        .HasValue ||
                     ap.Plan
                        .FechaVigenciaHasta
                        .Value.Date >=
                        fechaConsulta))
                // El plan más beneficioso es el de MENOR coseguro para el afiliado.
                .OrderBy(ap =>
                    ap.Plan
                        .PorcentajeCoseguroAfiliado)
                // Como desempate, el más reciente (el que el afiliado tiene más actualizado).
                .ThenByDescending(ap =>
                    ap.FechaAlta)
                .FirstOrDefaultAsync();
        }

        // Obtiene un plan de cobertura activo por su ID.
        // Se usa para validar que el plan solicitado explícitamente exista y esté vigente.
        public async Task<Plan?>
            ObtenerPlanActivoAsync(
                int idPlan)
        {
            return await _context.Planes
                .AsNoTracking()
                .FirstOrDefaultAsync(p =>
                    p.IdPlan ==
                    idPlan &&
                    p.EsActivo);
        }

        // Obtiene una prestación médica activa por su ID.
        // Se usa para validar que la prestación a autorizar exista en el catálogo.
        public async Task<Prestacion?>
            ObtenerPrestacionActivaAsync(
                int idPrestacion)
        {
            return await _context.Prestaciones
                .AsNoTracking()
                .FirstOrDefaultAsync(p =>
                    p.IdPrestacion ==
                    idPrestacion &&
                    p.EsActivo);
        }

        // Verifica que un prestador esté habilitado para operar en una institución.
        // AnyAsync devuelve true/false → no carga entidades completas, más eficiente.
        public async Task<bool>
            ExistePrestadorInstitucionActivaAsync(
                int idPrestador,
                int idInstitucion)
        {
            return await _context
                .PrestadoresInstituciones
                .AnyAsync(pi =>
                    pi.IdPrestador ==
                        idPrestador &&

                    pi.IdInstitucion ==
                        idInstitucion &&

                    pi.EsActivo);
        }

        // Verifica que un prestador esté habilitado para brindar una prestación.
        // Si no existe esta relación activa, el prestador no puede solicitar
        // autorizaciones para esa prestación.
        public async Task<bool>
            ExistePrestadorPrestacionActivaAsync(
                int idPrestador,
                int idPrestacion)
        {
            return await _context
                .PrestadoresPrestaciones
                .AnyAsync(pp =>
                    pp.IdPrestador ==
                        idPrestador &&

                    pp.IdPrestacion ==
                        idPrestacion &&

                    pp.EsActivo);
        }

        // =====================================================================
        // ObtenerUsoAnualAsync
        // REGLA DE NEGOCIO: Calcula cuántas unidades de una prestación ya fue
        // autorizada para un afiliado en un año determinado.
        //
        // Se usa para comparar con el TopeAnual de la prestación y determinar
        // si el afiliado ya agotó su cupo anual.
        //
        // SumAsync(CantidadAutorizada) → SELECT SUM(CantidadAutorizada) ... WHERE ...
        // El cast (int?) permite que SumAsync devuelva null si no hay filas,
        // y el ?? 0 lo convierte a 0 en ese caso.
        // =====================================================================
        public async Task<int>
            ObtenerUsoAnualAsync(
                int idAfiliado,
                int idPrestacion,
                int anio)
        {
            return await _context
                .AfiliadosPrestacionesUsos
                .Where(apu =>
                    apu.IdAfiliado ==
                        idAfiliado &&

                    apu.IdPrestacion ==
                        idPrestacion &&

                    apu.Anio ==
                        anio)
                .SumAsync(apu =>
                    (int?)apu
                        .CantidadAutorizada)
                ?? 0;
        }

        // =====================================================================
        // RegistrarUsoAsync
        // Registra o acumula el uso de una prestación para un afiliado en un
        // mes/año específico, en la tabla AfiliadoPrestacionUso.
        //
        // Patrón INSERT OR UPDATE (upsert):
        //   - Si ya existe un registro para ese afiliado/prestación/año/mes,
        //     se suma la cantidad al valor existente (UPDATE).
        //   - Si no existe, se crea un registro nuevo (INSERT).
        //
        // Finalmente SaveChangesAsync() persiste el cambio en la BD.
        // =====================================================================
        public async Task RegistrarUsoAsync(
            int idAfiliado,
            int idPrestacion,
            int anio,
            int mes,
            int cantidad)
        {
            // Se busca si ya existe un registro de uso para ese período.
            var uso =
                await _context
                    .AfiliadosPrestacionesUsos
                    .FirstOrDefaultAsync(apu =>
                        apu.IdAfiliado ==
                            idAfiliado &&

                        apu.IdPrestacion ==
                            idPrestacion &&

                        apu.Anio ==
                            anio &&

                        apu.Mes ==
                            mes);

            if (uso is null)
            {
                // No existe registro → se crea uno nuevo (INSERT).
                uso =
                    new AfiliadoPrestacionUso
                    {
                        IdAfiliado =
                            idAfiliado,

                        IdPrestacion =
                            idPrestacion,

                        Anio =
                            anio,

                        Mes =
                            mes,

                        CantidadAutorizada =
                            cantidad
                    };

                _context
                    .AfiliadosPrestacionesUsos
                    .Add(uso);
            }
            else
            {
                // Ya existe → se acumula la cantidad adicional (UPDATE).
                uso.CantidadAutorizada +=
                    cantidad;
            }

            // Persiste el INSERT o UPDATE en la base de datos.
            await _context
                .SaveChangesAsync();
        }

        // =====================================================================
        // CrearSolicitudAsync
        // Guarda en la BD una lista de autorizaciones que comparten el mismo
        // número de solicitud (SOL-AAAA-NNNNNN), asignando a cada una un
        // número de autorización individual (AUT-AAAA-NNNNNN).
        //
        // USA TRANSACCIÓN con nivel de aislamiento SERIALIZABLE para evitar
        // que dos solicitudes simultáneas obtengan el mismo número.
        // SERIALIZABLE es el nivel más estricto: bloquea las filas leídas
        // hasta que la transacción confirme (COMMIT) o revierta (ROLLBACK).
        //
        // Algoritmo de numeración automática:
        //   1. Se busca el último número SOL-AAAA-* y AUT-AAAA-* del año.
        //   2. Se extrae la parte numérica (secuencia) con ObtenerSecuencia().
        //   3. Se incrementa en 1 y se formatea con 6 dígitos (D6).
        //   4. Todos los ítems de la solicitud comparten el mismo NumeroSolicitud
        //      pero tienen NumeroAutorizacion individuales consecutivos.
        // =====================================================================
        public async Task<List<Autorizacion>>
            CrearSolicitudAsync(
                List<Autorizacion>
                    autorizaciones)
        {
            // BeginTransactionAsync abre una transacción explícita.
            // "await using" garantiza que se libere aunque haya excepciones.
            await using var transaccion =
                await _context.Database
                    .BeginTransactionAsync(
                        IsolationLevel.Serializable);

            try
            {
                var anio =
                    DateTime.Today.Year;

                // Prefijos para los números de solicitud y autorización del año actual.
                var prefijoSolicitud =
                    $"SOL-{anio}-";

                var prefijoAutorizacion =
                    $"AUT-{anio}-";

                // Se busca el último número de solicitud del año para calcular
                // la próxima secuencia. OrderByDescending + FirstOrDefault
                // es más eficiente que MAX() en strings porque aprovecha el índice.
                var ultimoNumeroSolicitud =
                    await _context
                        .Autorizaciones
                        .Where(a =>
                            a.NumeroSolicitud
                                .StartsWith(
                                    prefijoSolicitud))
                        .OrderByDescending(a =>
                            a.NumeroSolicitud)
                        .Select(a =>
                            a.NumeroSolicitud)
                        .FirstOrDefaultAsync();

                // Ídem para el último número de autorización.
                var ultimoNumeroAutorizacion =
                    await _context
                        .Autorizaciones
                        .Where(a =>
                            a.NumeroAutorizacion
                                .StartsWith(
                                    prefijoAutorizacion))
                        .OrderByDescending(a =>
                            a.NumeroAutorizacion)
                        .Select(a =>
                            a.NumeroAutorizacion)
                        .FirstOrDefaultAsync();

                // ObtenerSecuencia extrae el número final del string (ej: "SOL-2025-000007" → 7).
                // +1 porque esta es la NUEVA solicitud.
                var secuenciaSolicitud =
                    ObtenerSecuencia(
                        ultimoNumeroSolicitud)
                    + 1;

                // Para las autorizaciones, el +1 se hace dentro del foreach.
                var secuenciaAutorizacion =
                    ObtenerSecuencia(
                        ultimoNumeroAutorizacion);

                // Número de solicitud compartido por todos los ítems (ej: SOL-2025-000008).
                var numeroSolicitud =
                    $"{prefijoSolicitud}" +
                    $"{secuenciaSolicitud:D6}";

                // Asignamos números a cada autorización individual.
                foreach (var autorizacion
                    in autorizaciones)
                {
                    // Cada ítem incrementa la secuencia de autorización.
                    secuenciaAutorizacion++;

                    // Todos comparten el mismo número de solicitud.
                    autorizacion
                        .NumeroSolicitud =
                        numeroSolicitud;

                    // Pero cada uno tiene su propio número de autorización (ej: AUT-2025-000009).
                    autorizacion
                        .NumeroAutorizacion =
                        $"{prefijoAutorizacion}" +
                        $"{secuenciaAutorizacion:D6}";
                }

                // AddRange agrega todas las autorizaciones al contexto para INSERT.
                _context
                    .Autorizaciones
                    .AddRange(
                        autorizaciones);

                // SaveChangesAsync ejecuta el INSERT en la BD (dentro de la transacción).
                await _context
                    .SaveChangesAsync();

                // CommitAsync confirma la transacción → los datos quedan persistidos.
                await transaccion
                    .CommitAsync();

                // Retorna la lista con los IDs y números asignados por la BD.
                return autorizaciones;
            }
            catch
            {
                // Si algo falla, RollbackAsync revierte todos los cambios de la transacción.
                await transaccion
                    .RollbackAsync();

                // Se re-lanza la excepción para que la capa superior la maneje.
                throw;
            }
        }

        // =====================================================================
        // ActualizarAsync
        // Persiste los cambios de estado de una autorización existente.
        // Update() marca la entidad como modificada en el contexto de EF Core.
        // SaveChangesAsync() ejecuta el UPDATE en la BD.
        // =====================================================================
        public async Task ActualizarAsync(
            Autorizacion autorizacion)
        {
            _context.Autorizaciones
                .Update(autorizacion);

            await _context
                .SaveChangesAsync();
        }

        // =====================================================================
        // AutorizarManualAsync
        // Autorización manual realizada por un auditor médico.
        // Combina en una misma transacción SERIALIZABLE:
        //   1. El UPDATE del estado de la autorización (Estado = "Autorizada").
        //   2. El registro del uso mensual (INSERT o UPDATE en AfiliadoPrestacionUso).
        //
        // Usar una transacción es CRÍTICO aquí: si se actualiza la autorización
        // pero falla el registro de uso (o viceversa), la BD quedaría inconsistente.
        // La transacción garantiza que ambas operaciones ocurran o ninguna.
        // =====================================================================
        public async Task AutorizarManualAsync(
            Autorizacion autorizacion)
        {
            await using var transaccion =
                await _context.Database
                    .BeginTransactionAsync(
                        IsolationLevel.Serializable);

            try
            {
                // 1. Se actualiza el estado de la autorización.
                _context.Autorizaciones
                    .Update(autorizacion);

                // Se extrae el año y mes de la fecha de autorización
                // para registrar el uso en el período correcto.
                var anio =
                    autorizacion
                        .FechaAutorizacion!
                        .Value
                        .Year;

                var mes =
                    autorizacion
                        .FechaAutorizacion!
                        .Value
                        .Month;

                // 2. Patrón upsert: buscar si ya hay uso para ese período.
                var uso =
                    await _context
                        .AfiliadosPrestacionesUsos
                        .FirstOrDefaultAsync(apu =>
                            apu.IdAfiliado ==
                                autorizacion
                                    .IdAfiliado &&

                            apu.IdPrestacion ==
                                autorizacion
                                    .IdPrestacion &&

                            apu.Anio ==
                                anio &&

                            apu.Mes ==
                                mes);

                if (uso is null)
                {
                    // No existe → INSERT del registro de uso mensual.
                    uso =
                        new AfiliadoPrestacionUso
                        {
                            IdAfiliado =
                                autorizacion
                                    .IdAfiliado,

                            IdPrestacion =
                                autorizacion
                                    .IdPrestacion,

                            Anio =
                                anio,

                            Mes =
                                mes,

                            CantidadAutorizada =
                                autorizacion
                                    .Cantidad
                        };

                    _context
                        .AfiliadosPrestacionesUsos
                        .Add(uso);
                }
                else
                {
                    // Ya existe → UPDATE: se acumula la cantidad autorizada.
                    uso.CantidadAutorizada +=
                        autorizacion.Cantidad;
                }

                // Ejecuta ambos cambios (UPDATE de autorizacion + INSERT/UPDATE de uso).
                await _context
                    .SaveChangesAsync();

                // Confirma la transacción solo si ambas operaciones tuvieron éxito.
                await transaccion
                    .CommitAsync();
            }
            catch
            {
                // Si cualquier operación falla, se revierten AMBOS cambios.
                await transaccion
                    .RollbackAsync();

                throw;
            }
        }

        // =====================================================================
        // CrearConsultaCompleta (método privado auxiliar)
        // Centraliza la carga de relaciones (JOINs) para evitar repetir los
        // mismos Include() en cada método que necesita una autorización completa.
        //
        // Retorna IQueryable<Autorizacion> → una consulta SIN ejecutar todavía.
        // Los métodos que lo llaman pueden agregarle filtros (Where) antes de
        // materializar (ToListAsync / FirstOrDefaultAsync).
        //
        // Include() equivale a LEFT JOIN en SQL:
        //   - Afiliado: datos del beneficiario
        //   - PlanSolicitado: plan pedido por el prestador
        //   - PlanFinal: plan con el que se autorizó (puede diferir del solicitado)
        //   - Cie10: diagnóstico de la prestación
        //   - Prestador: médico/clínica que solicita la autorización
        //   - Institucion: establecimiento donde se realizará la prestación
        //   - Prestacion: procedimiento o estudio médico a autorizar
        //   - UsuarioSolicitante: usuario del sistema que ingresó la solicitud
        //   - UsuarioUltimaAccion: usuario que realizó la última modificación
        // =====================================================================
        private IQueryable<Autorizacion>
            CrearConsultaCompleta()
        {
            return _context.Autorizaciones
                .Include(a => a.Afiliado)
                .Include(a =>
                    a.PlanSolicitado)
                .Include(a =>
                    a.PlanFinal)
                .Include(a =>
                    a.Cie10)
                .Include(a =>
                    a.Prestador)
                .Include(a =>
                    a.Institucion)
                .Include(a =>
                    a.Prestacion)
                .Include(a =>
                    a.UsuarioSolicitante)
                .Include(a =>
                    a.UsuarioUltimaAccion);
        }

        // =====================================================================
        // ObtenerSecuencia (método privado estático)
        // Extrae la parte numérica del final de un número de solicitud/autorización.
        // Ejemplo: "SOL-2025-000042" → Split('-') → ["SOL","2025","000042"]
        //          LastOrDefault() → "000042"
        //          int.TryParse() → 42
        //
        // Si el string es null, vacío o no parseable, retorna 0.
        // Es estático porque no necesita acceder a ningún campo de instancia.
        // =====================================================================
        private static int ObtenerSecuencia(
            string? numero)
        {
            if (string.IsNullOrWhiteSpace(
                numero))
            {
                return 0;
            }

            var ultimaParte =
                numero
                    .Split('-')
                    .LastOrDefault();

            return int.TryParse(
                ultimaParte,
                out var secuencia)
                    ? secuencia
                    : 0;
        }
    }
}
