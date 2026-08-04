using SSI.API.DTOs.Autorizaciones;
using SSI.API.DTOs.Common;
using SSI.API.Interfaces;
using SSI.API.Models;

// ============================================================
// AutorizacionService.cs
// ============================================================
// Este es el SERVICIO CENTRAL del sistema SSI (Sistema de
// Solicitudes de autorizaciones médicas de obra social).
//
// Responsabilidad principal:
//   Contiene toda la lógica de negocio relacionada con el
//   ciclo de vida de una autorización médica:
//     - Crear una solicitud de autorización
//     - Autorizar, rechazar, cambiar plan o anular
//     - Consultar autorizaciones con control de acceso por rol
//
// Patrón de diseño utilizado:
//   "Servicio de aplicación" dentro de una arquitectura en
//   capas (Controller → Service → Repository → BD).
//   El servicio nunca accede directamente a la base de datos;
//   delega eso al IAutorizacionRepository (_repository).
//
// Roles del sistema:
//   - Afiliado   → solo puede consultar sus propias autorizaciones
//   - Prestador  → crea solicitudes y anula las propias
//   - Empleado   → crea solicitudes, anula cualquiera, ve todo
//   - Auditor    → autoriza, rechaza, cambia el plan; ve todo
//
// Estados posibles de una autorización:
//   "En revisión"              → recién creada, espera al Auditor
//   "Autorizada"               → aprobada (manual o automáticamente)
//   "Rechazada"                → denegada por el Auditor
//   "Anulada"                  → cancelada por Prestador/Empleado
//   "Pendiente de ampliación"  → el Auditor pide más información
// ============================================================

namespace SSI.API.Services
{
    // AutorizacionService implementa la interfaz IAutorizacionService.
    // Esto permite usar inyección de dependencias y facilita los tests
    // unitarios (se puede reemplazar con un mock de la interfaz).
    public class AutorizacionService
        : IAutorizacionService
    {
        // _repository es la única dependencia de este servicio.
        // Todos los accesos a la base de datos pasan por aquí.
        // El guión bajo al inicio es convención para campos privados.
        private readonly
            IAutorizacionRepository
            _repository;

        // Constructor: el framework ASP.NET Core inyecta
        // automáticamente una instancia de IAutorizacionRepository
        // cuando se crea este servicio. Esto se llama
        // "Inyección de Dependencias" (Dependency Injection).
        public AutorizacionService(
            IAutorizacionRepository repository)
        {
            _repository = repository;
        }

        // ============================================================
        // MÉTODO: ObtenerPaginadoAsync
        // ============================================================
        // Devuelve una página de autorizaciones, filtrando según el
        // rol del usuario que consulta.
        //
        // Tipo de retorno: tupla (Resultado, Error).
        //   - Si todo va bien: (PagedResponse con datos, null)
        //   - Si hay error:    (null, mensaje de error)
        //
        // Parámetros:
        //   pagina        → número de página solicitada (base 1)
        //   tamanioPagina → cuántos registros por página
        //   buscar        → texto libre para filtrar (opcional)
        //   estado        → filtro por estado (opcional)
        //   idUsuario     → ID del usuario autenticado (JWT)
        //   rol           → rol del usuario (Afiliado/Prestador/etc.)
        // ============================================================
        public async Task<(
            PagedResponseDto<
                AutorizacionResumenDto>? Resultado,
            string? Error)>
            ObtenerPaginadoAsync(
                int pagina,
                int tamanioPagina,
                string? buscar,
                string? estado,
                string idUsuario,
                string rol)
        {
            // Sanitización del número de página:
            // Si alguien manda pagina=0 o negativo, lo corregimos a 1.
            pagina =
                pagina < 1
                    ? 1
                    : pagina;

            // Sanitización del tamaño de página usando switch expression:
            //   < 1   → forzamos a 10 (mínimo razonable)
            //   > 100 → forzamos a 100 (máximo para no sobrecargar la BD)
            //   _     → valor aceptado tal cual viene
            tamanioPagina =
                tamanioPagina switch
                {
                    < 1 => 10,
                    > 100 => 100,
                    _ => tamanioPagina
                };

            // Obtenemos los filtros de visibilidad según el rol.
            // Un Afiliado solo ve sus propias autorizaciones (IdAfiliado).
            // Un Prestador solo ve las suyas (IdPrestador).
            // Empleado y Auditor ven todo (ambos filtros = null).
            var filtros =
                await ObtenerFiltrosUsuarioAsync(
                    idUsuario,
                    rol);

            // Si el usuario tiene un problema de configuración
            // (ej. Prestador sin vinculación), devolvemos el error.
            if (filtros.Error is not null)
            {
                return (
                    null,
                    filtros.Error);
            }

            // Delegamos al repositorio la consulta paginada real a la BD.
            // Le pasamos los filtros de visibilidad para que el SQL
            // filtre automáticamente por afiliado o prestador si corresponde.
            var resultado =
                await _repository
                    .ObtenerPaginadoAsync(
                        pagina,
                        tamanioPagina,
                        buscar,
                        estado,
                        filtros.IdAfiliado,
                        filtros.IdPrestador);

            // Calculamos cuántas páginas hay en total.
            // Math.Ceiling redondea hacia arriba para incluir el último
            // bloque aunque no esté completo (ej. 11 items / 10 = 2 páginas).
            var totalPaginas =
                resultado.TotalRegistros == 0
                    ? 0
                    : (int)Math.Ceiling(
                        resultado.TotalRegistros /
                        (double)tamanioPagina);

            // Construimos el DTO de respuesta paginada y lo devolvemos.
            // Cada Autorizacion del modelo se convierte a AutorizacionResumenDto
            // mediante el método privado MapearResumenDto (solo campos esenciales
            // para listar, no todos los detalles completos).
            return (
                new PagedResponseDto<
                    AutorizacionResumenDto>
                {
                    Items =
                        resultado.Items
                            .Select(
                                MapearResumenDto)
                            .ToList(),

                    PaginaActual =
                        pagina,

                    TamanioPagina =
                        tamanioPagina,

                    TotalRegistros =
                        resultado
                            .TotalRegistros,

                    TotalPaginas =
                        totalPaginas
                },
                null);
        }

        // ============================================================
        // MÉTODO: ObtenerPorIdAsync
        // ============================================================
        // Devuelve el detalle completo de UNA autorización por su ID,
        // verificando que el usuario tenga permiso para verla.
        //
        // Control de acceso (autorización a nivel de recurso):
        //   - Afiliado: solo puede ver autorizaciones que le pertenecen
        //   - Prestador: solo puede ver las de su propiedad
        //   - Empleado/Auditor: pueden ver cualquier autorización
        // ============================================================
        public async Task<(
            AutorizacionDto? Autorizacion,
            string? Error)>
            ObtenerPorIdAsync(
                int id,
                string idUsuario,
                string rol)
        {
            // Primero buscamos la autorización en la BD por su ID primario.
            // Si no existe, devolvemos error 404-like.
            var autorizacion =
                await _repository
                    .ObtenerPorIdAsync(id);

            if (autorizacion is null)
            {
                return (
                    null,
                    "No se encontró la autorización.");
            }

            // Obtenemos los filtros de visibilidad del usuario actual.
            // Estos filtros nos dicen a qué afiliado o prestador pertenece
            // el usuario autenticado (si aplica según su rol).
            var filtros =
                await ObtenerFiltrosUsuarioAsync(
                    idUsuario,
                    rol);

            if (filtros.Error is not null)
            {
                return (
                    null,
                    filtros.Error);
            }

            // Si el usuario es Afiliado, verificamos que la autorización
            // le corresponda. Si el ID no coincide, denegamos el acceso.
            // Esto evita que un afiliado espíe las autorizaciones de otro.
            if (filtros.IdAfiliado.HasValue &&
                autorizacion.IdAfiliado !=
                filtros.IdAfiliado.Value)
            {
                return (
                    null,
                    "No tiene permiso para consultar esta autorización.");
            }

            // Mismo control para el Prestador: solo puede ver las
            // autorizaciones que él mismo generó.
            if (filtros.IdPrestador.HasValue &&
                autorizacion.IdPrestador !=
                filtros.IdPrestador.Value)
            {
                return (
                    null,
                    "No tiene permiso para consultar esta autorización.");
            }

            // Todo está bien: mapeamos el modelo completo al DTO detallado
            // (AutorizacionDto incluye coseguros, planes, fechas, etc.).
            return (
                MapearDto(autorizacion),
                null);
        }

        // ============================================================
        // MÉTODO: CrearSolicitudAsync  ★ EL MÁS IMPORTANTE ★
        // ============================================================
        // Crea una o más autorizaciones médicas a partir de un DTO
        // que contiene una lista de prestaciones a solicitar para
        // un afiliado, hechas por un prestador (médico/clínica).
        //
        // Una solicitud puede agrupar múltiples prestaciones, pero
        // en la BD cada prestación genera su propio registro de
        // Autorizacion (relación 1 solicitud → N autorizaciones).
        //
        // FLUJO COMPLETO (11 pasos):
        //   1. Validar que el rol tenga permiso para crear
        //   2. Validar que la lista de prestaciones no esté vacía
        //   3. Detectar prestaciones repetidas en la misma solicitud
        //   4. Verificar identidad del usuario autenticado
        //   5. Controlar que el Prestador solo cree para sí mismo
        //   6. Verificar que afiliado y prestador existan y estén activos
        //   7. Obtener el plan más beneficioso del afiliado
        //   8. Validar institución (si aplica) y relación prestador-institución
        //   9. Validar diagnóstico CIE10 (si aplica)
        //  10. Por cada prestación: validar, calcular coseguros,
        //      evaluar autorización automática, construir entidad
        //  11. Persistir, registrar uso anual, y retornar resultado
        // ============================================================
        public async Task<(
            AutorizacionSolicitudResultadoDto?
                Resultado,
            string? Error)>
            CrearSolicitudAsync(
                AutorizacionSolicitudCreateDto dto,
                string idUsuario,
                string rol)
        {
            // ── PASO 1: Control de permisos por rol ─────────────────
            // Solo Prestadores y Empleados pueden iniciar una solicitud.
            // Afiliados y Auditores no pueden crear solicitudes.
            if (rol != "Prestador" &&
                rol != "Empleado")
            {
                return (
                    null,
                    "No tiene permiso para crear solicitudes.");
            }

            // ── PASO 2: Validar que haya al menos una prestación ─────
            // Una solicitud sin prestaciones no tiene sentido de negocio.
            if (dto.Prestaciones is null ||
                dto.Prestaciones.Count == 0)
            {
                return (
                    null,
                    "Debe ingresar al menos una prestación.");
            }

            // ── PASO 3: Detectar prestaciones duplicadas ─────────────
            // GroupBy agrupa por IdPrestacion; si algún grupo tiene
            // más de 1 elemento, hay una prestación repetida.
            // Ejemplo: si el usuario envía dos veces la prestación ID=5,
            // el GroupBy tendrá un grupo con Count() = 2 → error.
            var prestacionesRepetidas =
                dto.Prestaciones
                    .GroupBy(
                        p => p.IdPrestacion)
                    .Any(
                        g => g.Count() > 1);

            if (prestacionesRepetidas)
            {
                return (
                    null,
                    "No puede repetir una prestación dentro de la misma solicitud.");
            }

            // ── PASO 4: Cargar el usuario autenticado ────────────────
            // El idUsuario viene del token JWT. Lo usamos para obtener
            // los datos completos del usuario desde la BD (incluyendo
            // su vínculo con el prestador, si es rol Prestador).
            var usuario =
                await _repository
                    .ObtenerUsuarioAsync(
                        idUsuario);

            if (usuario is null)
            {
                return (
                    null,
                    "No se encontró el usuario autenticado.");
            }

            // ── PASO 5: Verificar identidad del Prestador ────────────
            // Un Prestador solo puede crear solicitudes en su propio
            // nombre. No puede "hacerse pasar" por otro prestador.
            // Esto evita fraudes: si el DTO trae IdPrestador=99 pero
            // el usuario autenticado es el prestador 7, se rechaza.
            if (rol == "Prestador")
            {
                if (!usuario
                    .IdPrestador
                    .HasValue)
                {
                    return (
                        null,
                        "El usuario Prestador no se encuentra vinculado con un prestador.");
                }

                if (usuario
                    .IdPrestador
                    .Value !=
                    dto.IdPrestador)
                {
                    return (
                        null,
                        "Un prestador solamente puede crear solicitudes a su propio nombre.");
                }
            }

            // ── PASO 6a: Verificar que el afiliado exista y esté activo
            // Si el afiliado fue dado de baja, no puede recibir servicios.
            var afiliado =
                await _repository
                    .ObtenerAfiliadoActivoAsync(
                        dto.IdAfiliado);

            if (afiliado is null)
            {
                return (
                    null,
                    "No se encontró el afiliado o se encuentra inactivo.");
            }

            // ── PASO 6b: Verificar que el prestador exista y esté activo
            var prestador =
                await _repository
                    .ObtenerPrestadorActivoAsync(
                        dto.IdPrestador);

            if (prestador is null)
            {
                return (
                    null,
                    "No se encontró el prestador o se encuentra inactivo.");
            }

            // ── PASO 7: Obtener el Plan Más Beneficioso del afiliado ─
            // Un afiliado puede estar inscripto en varios planes.
            // El "más beneficioso" es el de MENOR PorcentajeCoseguroAfiliado
            // (o sea, el que le hace pagar menos al afiliado).
            // El repositorio lo calcula con ORDER BY PorcentajeCoseguroAfiliado ASC.
            // fechaSolicitud se usa para verificar que el plan esté vigente
            // a la fecha de hoy (FechaVigenciaDesde ≤ hoy ≤ FechaVigenciaHasta).
            var fechaSolicitud =
                DateTime.Now;

            var afiliadoPlan =
                await _repository
                    .ObtenerPlanMasBeneficiosoAsync(
                        dto.IdAfiliado,
                        fechaSolicitud);

            if (afiliadoPlan is null)
            {
                return (
                    null,
                    "El afiliado no posee ningún plan activo y vigente.");
            }

            // ── PASO 8: Validar institución (opcional) ───────────────
            // Si la solicitud se hace en una institución (clínica/hospital),
            // verificamos: (a) que la institución exista y esté activa,
            // y (b) que el prestador tenga habilitación en esa institución.
            if (dto.IdInstitucion.HasValue)
            {
                var institucion =
                    await _repository
                        .ObtenerInstitucionActivaAsync(
                            dto.IdInstitucion.Value);

                if (institucion is null)
                {
                    return (
                        null,
                        "No se encontró la institución o se encuentra inactiva.");
                }

                // Verificamos la relación prestador ↔ institución.
                // Un médico habilitado en el Hospital A no puede
                // atender bajo el nombre del Hospital B.
                var relacionInstitucion =
                    await _repository
                        .ExistePrestadorInstitucionActivaAsync(
                            dto.IdPrestador,
                            dto.IdInstitucion.Value);

                if (!relacionInstitucion)
                {
                    return (
                        null,
                        "El prestador no se encuentra habilitado en la institución seleccionada.");
                }
            }

            // ── PASO 9: Validar diagnóstico CIE10 (opcional) ─────────
            // CIE10 es la Clasificación Internacional de Enfermedades.
            // Si se informa un diagnóstico, debe ser un código válido y activo.
            if (dto.IdCie10.HasValue)
            {
                var cie10 =
                    await _repository
                        .ObtenerCie10ActivoAsync(
                            dto.IdCie10.Value);

                if (cie10 is null)
                {
                    return (
                        null,
                        "No se encontró el diagnóstico CIE10 o se encuentra inactivo.");
                }
            }

            // ── PASO 10: Procesar cada prestación individualmente ────
            // Aquí está el núcleo del método. Por cada prestación
            // solicitada, repetimos el ciclo de validaciones y cálculos,
            // y creamos un objeto Autorizacion independiente.
            var autorizaciones =
                new List<Autorizacion>();

            foreach (var item
                in dto.Prestaciones)
            {
                // 10a. Verificar que la prestación existe y está activa.
                var prestacion =
                    await _repository
                        .ObtenerPrestacionActivaAsync(
                            item.IdPrestacion);

                if (prestacion is null)
                {
                    return (
                        null,
                        $"No se encontró la prestación con ID {item.IdPrestacion} o se encuentra inactiva.");
                }

                // 10b. Verificar que el prestador esté habilitado para
                // realizar esta prestación específica.
                // No todos los médicos pueden hacer todos los procedimientos.
                var relacionPrestacion =
                    await _repository
                        .ExistePrestadorPrestacionActivaAsync(
                            dto.IdPrestador,
                            item.IdPrestacion);

                if (!relacionPrestacion)
                {
                    return (
                        null,
                        $"El prestador no se encuentra habilitado para realizar la prestación {prestacion.Codigo} - {prestacion.Descripcion}.");
                }

                // 10c. Validar coherencia del campo presupuesto.
                // Regla: si EsPorPresupuesto=true → el importe es OBLIGATORIO
                //        si EsPorPresupuesto=false → el importe NO debe venir
                // El método ValidarPresupuesto devuelve null si está OK,
                // o el mensaje de error si hay inconsistencia.
                var validacionPresupuesto =
                    ValidarPresupuesto(
                        prestacion,
                        item);

                if (validacionPresupuesto
                    is not null)
                {
                    return (
                        null,
                        validacionPresupuesto);
                }

                // 10d. Calcular el valor económico de la prestación.
                // Si EsPorPresupuesto=true  → valor = ImportePresupuesto
                // Si EsPorPresupuesto=false → valor = ImporteBase × Cantidad
                // (ver método privado CalcularValorPrestacion)
                var valorPrestacion =
                    CalcularValorPrestacion(
                        prestacion,
                        item);

                // 10e. Calcular los coseguros.
                // El porcentaje de coseguro del afiliado viene del plan
                // más beneficioso que encontramos en el Paso 7.
                var porcentajeAfiliado =
                    afiliadoPlan
                        .Plan
                        .PorcentajeCoseguroAfiliado;

                // CoseguroAfiliado = ValorPrestacion × PorcentajeCoseguroAfiliado / 100
                // Ejemplo: valor=$10.000, porcentaje=20% → coseguro afiliado=$2.000
                var coseguroAfiliado =
                    CalcularCoseguroAfiliado(
                        valorPrestacion,
                        porcentajeAfiliado);

                // CoseguroObraSocial = ValorPrestacion - CoseguroAfiliado
                // Ejemplo: valor=$10.000, coseguro afiliado=$2.000 → OS paga $8.000
                var coseguroObraSocial =
                    valorPrestacion -
                    coseguroAfiliado;

                // 10f. Consultar el uso anual actual de esta prestación
                // para este afiliado en el año corriente.
                // usoAnual = cuántas veces YA usó esta prestación en 2025.
                // Este dato es esencial para la regla del Tope Anual.
                var usoAnual =
                    await _repository
                        .ObtenerUsoAnualAsync(
                            dto.IdAfiliado,
                            item.IdPrestacion,
                            fechaSolicitud.Year);

                // 10g. ¿Puede autorizarse automáticamente?
                // Esta es la DECISIÓN MÁS IMPORTANTE del método.
                // Ver PuedeAutorizarAutomaticamente() para la lógica completa.
                // Regla resumida:
                //   Si EsPorPresupuesto=true                → NO (siempre va al Auditor)
                //   Si TopeAnual=0                          → NO (sin tope configurado)
                //   Si (usoAnual + cantidad) > TopeAnual    → NO (excede el tope)
                //   Si (usoAnual + cantidad) ≤ TopeAnual    → SÍ (autorización automática)
                var autorizaAutomaticamente =
                    PuedeAutorizarAutomaticamente(
                        prestacion,
                        usoAnual,
                        item.Cantidad);

                // 10h. Determinar estado inicial según la decisión anterior.
                // Autorización automática → "Autorizada" (sin intervención humana)
                // Requiere revisión       → "En revisión" (el Auditor debe actuar)
                var estadoInicial =
                    autorizaAutomaticamente
                        ? "Autorizada"
                        : "En revisión";

                // 10i. Establecer las fechas según el estado.
                // Si se autoriza automáticamente, las fechas se setean ahora mismo.
                // Si va al Auditor, quedan en null hasta que él tome la decisión.
                var fechaAutorizacion =
                    autorizaAutomaticamente
                        ? fechaSolicitud
                        : (DateTime?)null;

                var fechaRespuesta =
                    autorizaAutomaticamente
                        ? fechaSolicitud
                        : (DateTime?)null;

                // La autorización vence 30 días después de ser aprobada.
                // Si aún no fue aprobada, la fecha de vencimiento de
                // la autorización es null (no hay autorización todavía).
                var fechaVencimientoAutorizacion =
                    autorizaAutomaticamente
                        ? fechaSolicitud
                            .Date
                            .AddDays(30)
                        : (DateTime?)null;

                // 10j. Construir el objeto Autorizacion y agregarlo a la lista.
                // NumeroSolicitud y NumeroAutorizacion se generan en el
                // repositorio/BD (triggers o stored procedures) con el formato:
                //   NumeroSolicitud:    "SOL-AAAA-NNNNNN"
                //   NumeroAutorizacion: "AUT-AAAA-NNNNNN"
                // Por eso acá van como string.Empty (se completarán luego).
                //
                // IdPlanSolicitado = el plan vigente al momento de la solicitud.
                // IdPlanFinal = el plan con el que se liquida:
                //   - Si es automática: el mismo plan solicitado
                //   - Si va al Auditor: null hasta que él lo defina
                //     (puede cambiarlo con CambiarPlanAsync)
                autorizaciones.Add(
                    new Autorizacion
                    {
                        NumeroSolicitud =
                            string.Empty,

                        NumeroAutorizacion =
                            string.Empty,

                        IdAfiliado =
                            dto.IdAfiliado,

                        IdPlanSolicitado =
                            afiliadoPlan.IdPlan,

                        IdPlanFinal =
                            autorizaAutomaticamente
                                ? afiliadoPlan.IdPlan
                                : null,

                        IdCie10 =
                            dto.IdCie10,

                        DetalleSolicitud =
                            LimpiarTextoOpcional(
                                dto.DetalleSolicitud),

                        ObservacionAuditor =
                            null,

                        Observaciones =
                            LimpiarTextoOpcional(
                                dto.Observaciones),

                        IdPrestador =
                            dto.IdPrestador,

                        IdInstitucion =
                            dto.IdInstitucion,

                        IdPrestacion =
                            item.IdPrestacion,

                        Cantidad =
                            item.Cantidad,

                        EsPorPresupuesto =
                            prestacion
                                .EsPorPresupuesto,

                        // Si es por presupuesto, guardamos el importe
                        // redondeado al peso. Si no es por presupuesto,
                        // el campo queda en null.
                        ImportePresupuesto =
                            prestacion
                                .EsPorPresupuesto
                                    ? RedondearPesos(
                                        item
                                            .ImportePresupuesto!
                                            .Value)
                                    : null,

                        ValorPrestacion =
                            valorPrestacion,

                        CoseguroAfiliado =
                            coseguroAfiliado,

                        CoseguroObraSocial =
                            coseguroObraSocial,

                        FechaSolicitud =
                            fechaSolicitud,

                        FechaAutorizacion =
                            fechaAutorizacion,

                        FechaRespuesta =
                            fechaRespuesta,

                        // La solicitud también vence a los 30 días si
                        // el Auditor no la resuelve. Esto es independiente
                        // de la FechaVencimientoAutorizacion.
                        FechaVencimientoSolicitud =
                            fechaSolicitud
                                .Date
                                .AddDays(30),

                        FechaVencimientoAutorizacion =
                            fechaVencimientoAutorizacion,

                        Estado =
                            estadoInicial,

                        EsUrgente =
                            dto.EsUrgente,

                        IdUsuarioSolicitante =
                            idUsuario,

                        IdUsuarioUltimaAccion =
                            idUsuario
                    });
            }

            // ── PASO 11a: Persistir en la base de datos ──────────────
            // Mandamos TODAS las autorizaciones de una vez.
            // El repositorio las inserta en una transacción y les
            // asigna los números de solicitud/autorización correlativos.
            var creadas =
                await _repository
                    .CrearSolicitudAsync(
                        autorizaciones);

            // ── PASO 11b: Registrar el uso anual para las auto-aprobadas
            // Solo las que quedaron "Autorizada" automáticamente
            // deben sumar al contador de uso anual del afiliado.
            // Las que quedaron "En revisión" NO suman aún (sumarán
            // cuando el Auditor las autorice manualmente en AutorizarAsync).
            foreach (var creada in creadas)
            {
                if (creada.Estado ==
                    "Autorizada")
                {
                    await _repository
                        .RegistrarUsoAsync(
                            creada.IdAfiliado,
                            creada.IdPrestacion,
                            creada
                                .FechaSolicitud
                                .Year,
                            creada
                                .FechaSolicitud
                                .Month,
                            creada.Cantidad);
                }
            }

            // ── PASO 11c: Construir el DTO de resultado ───────────────
            // Usamos el número de solicitud de la primera autorización
            // creada (todas comparten el mismo NumeroSolicitud cuando
            // vienen de la misma petición).
            var resultado =
                new AutorizacionSolicitudResultadoDto
                {
                    NumeroSolicitud =
                        creadas
                            .First()
                            .NumeroSolicitud,

                    CantidadAutorizaciones =
                        creadas.Count
                };

            // Para cada registro creado, lo buscamos de nuevo en la BD
            // para obtener los datos completos con todas las relaciones
            // cargadas (afiliado, prestador, plan, etc.) y los mapeamos
            // al DTO completo AutorizacionDto.
            foreach (var creada in creadas)
            {
                var autorizacionCompleta =
                    await _repository
                        .ObtenerPorIdAsync(
                            creada
                                .IdAutorizacion);

                if (autorizacionCompleta
                    is not null)
                {
                    resultado
                        .Autorizaciones
                        .Add(
                            MapearDto(
                                autorizacionCompleta));
                }
            }

            return (
                resultado,
                null);
        }

        // ============================================================
        // MÉTODO: AutorizarAsync
        // ============================================================
        // Permite al AUDITOR aprobar manualmente una solicitud que
        // está en estado "En revisión".
        //
        // Diferencia clave con la autorización automática:
        //   - Automática (en CrearSolicitudAsync): el sistema decide
        //     sin intervención humana, basándose en el Tope Anual.
        //   - Manual (este método): un Auditor decide conscientemente
        //     luego de revisar la documentación de la solicitud.
        //
        // Acciones que realiza el Auditor al autorizar:
        //   1. La solicitud pasa de "En revisión" → "Autorizada"
        //   2. Se setean las fechas de autorización y vencimiento
        //   3. Se confirma el plan final (si no lo cambió antes,
        //      se usa el plan original de la solicitud)
        //   4. El repositorio registra el uso anual (AutorizarManualAsync
        //      incluye ese registro dentro de una transacción)
        // ============================================================
        public async Task<(
            AutorizacionDto? Autorizacion,
            string? Error)>
            AutorizarAsync(
                int id,
                AutorizacionAutorizarDto dto,
                string idUsuario)
        {
            // Buscamos la autorización. Si no existe, error.
            var autorizacion =
                await _repository
                    .ObtenerPorIdAsync(id);

            if (autorizacion is null)
            {
                return (
                    null,
                    "No se encontró la autorización.");
            }

            // Solo se puede autorizar si está "En revisión".
            // Una solicitud "Rechazada" o "Anulada" no puede
            // revivirse con este método.
            if (autorizacion.Estado !=
                "En revisión")
            {
                return (
                    null,
                    "Solo se puede autorizar una solicitud que se encuentre en revisión.");
            }

            var fecha =
                DateTime.Now;

            // Si el Auditor no cambió el plan,
            // queda como definitivo el utilizado
            // originalmente en la solicitud.
            // El operador ??= asigna solo si IdPlanFinal es null.
            // (El Auditor puede haber cambiado el plan previamente
            // con CambiarPlanAsync, en ese caso ya tiene valor.)
            autorizacion.IdPlanFinal ??=
                autorizacion.IdPlanSolicitado;

            // Cambio de estado: la solicitud queda aprobada.
            autorizacion.Estado =
                "Autorizada";

            // Fecha en que el Auditor tomó la decisión.
            autorizacion.FechaAutorizacion =
                fecha;

            // FechaRespuesta = cuándo se notificó al prestador/afiliado.
            autorizacion.FechaRespuesta =
                fecha;

            // La autorización tiene validez por 30 días desde hoy.
            // Después de ese plazo, el prestador no puede usarla.
            autorizacion
                .FechaVencimientoAutorizacion =
                fecha.Date.AddDays(30);

            // Observación opcional del Auditor (fundamento de la decisión).
            autorizacion.ObservacionAuditor =
                LimpiarTextoOpcional(
                    dto.ObservacionAuditor);

            // Trazabilidad: registramos quién fue el último en actuar.
            autorizacion.IdUsuarioUltimaAccion =
                idUsuario;

            // AutorizarManualAsync persiste el cambio de estado Y
            // además registra el uso anual del afiliado en la BD
            // (en una transacción, para consistencia).
            await _repository
                .AutorizarManualAsync(
                    autorizacion);

            // Recargamos el registro desde la BD para devolver
            // el objeto actualizado con todas las relaciones cargadas.
            var actualizada =
                await _repository
                    .ObtenerPorIdAsync(id);

            return (
                actualizada is null
                    ? null
                    : MapearDto(actualizada),
                null);
        }

        // ============================================================
        // MÉTODO: RechazarAsync
        // ============================================================
        // Permite al AUDITOR rechazar una solicitud en "En revisión".
        //
        // A diferencia de AutorizarAsync:
        //   - No se registra uso anual (la prestación no se realizó)
        //   - FechaAutorizacion y FechaVencimientoAutorizacion → null
        //     (no hay autorización que venza, porque fue rechazada)
        //   - La ObservacionAuditor es OBLIGATORIA al rechazar
        //     (el prestador/afiliado necesita saber el motivo)
        //
        // Estado final: "Rechazada" (estado terminal, no reversible)
        // ============================================================
        public async Task<(
            AutorizacionDto? Autorizacion,
            string? Error)>
            RechazarAsync(
                int id,
                AutorizacionRechazarDto dto,
                string idUsuario)
        {
            // Buscamos la autorización por ID.
            var autorizacion =
                await _repository
                    .ObtenerPorIdAsync(id);

            if (autorizacion is null)
            {
                return (
                    null,
                    "No se encontró la autorización.");
            }

            // Misma regla que AutorizarAsync: solo se puede actuar
            // sobre solicitudes que aún están siendo revisadas.
            if (autorizacion.Estado !=
                "En revisión")
            {
                return (
                    null,
                    "Solo se puede rechazar una solicitud que se encuentre en revisión.");
            }

            // Cambiamos el estado a "Rechazada".
            autorizacion.Estado =
                "Rechazada";

            // Registramos cuándo se tomó la decisión.
            autorizacion.FechaRespuesta =
                DateTime.Now;

            // Al rechazar, NO hay fecha de autorización ni vencimiento.
            // Estos campos se limpian explícitamente por claridad.
            autorizacion.FechaAutorizacion =
                null;

            autorizacion
                .FechaVencimientoAutorizacion =
                null;

            // La observación del Auditor es el fundamento del rechazo.
            // .Trim() elimina espacios al inicio y al final del texto.
            autorizacion.ObservacionAuditor =
                dto.ObservacionAuditor.Trim();

            // Registramos quién rechazó (trazabilidad).
            autorizacion.IdUsuarioUltimaAccion =
                idUsuario;

            // Persistimos con ActualizarAsync (método genérico de update).
            // No se necesita AutorizarManualAsync porque no hay uso anual
            // que registrar.
            await _repository
                .ActualizarAsync(
                    autorizacion);

            // Recargamos para devolver el objeto completo actualizado.
            var actualizada =
                await _repository
                    .ObtenerPorIdAsync(id);

            return (
                actualizada is null
                    ? null
                    : MapearDto(actualizada),
                null);
        }

        // ============================================================
        // MÉTODO: CambiarPlanAsync
        // ============================================================
        // Permite al AUDITOR cambiar el plan con el que se liquidará
        // una autorización que aún está "En revisión".
        //
        // ¿Por qué existe este método?
        //   Al crear la solicitud, el sistema asigna automáticamente
        //   el Plan Más Beneficioso del afiliado. Sin embargo, el Auditor
        //   puede considerar que debe aplicarse otro plan distinto.
        //   Al cambiar el plan, los coseguros se RECALCULAN porque el
        //   porcentaje de coseguro varía según el plan.
        //
        // Ejemplo:
        //   Plan A: 20% coseguro afiliado → afiliado paga $2.000 (de $10.000)
        //   Plan B: 30% coseguro afiliado → afiliado paga $3.000 (de $10.000)
        //   El Auditor cambia al Plan B → se recalcula todo automáticamente.
        //
        // IMPORTANTE: CambiarPlanAsync NO autoriza la solicitud.
        //   El estado sigue en "En revisión" después de cambiar el plan.
        //   Luego el Auditor deberá llamar a AutorizarAsync o RechazarAsync.
        // ============================================================
        public async Task<(
            AutorizacionDto? Autorizacion,
            string? Error)>
            CambiarPlanAsync(
                int id,
                AutorizacionCambiarPlanDto dto,
                string idUsuario)
        {
            // Buscamos la autorización por ID.
            var autorizacion =
                await _repository
                    .ObtenerPorIdAsync(id);

            if (autorizacion is null)
            {
                return (
                    null,
                    "No se encontró la autorización.");
            }

            // Solo se puede cambiar el plan mientras está "En revisión".
            // No tiene sentido cambiar el plan de algo ya resuelto.
            if (autorizacion.Estado !=
                "En revisión")
            {
                return (
                    null,
                    "Solo se puede cambiar el plan de una autorización que se encuentre en revisión.");
            }

            // Verificamos que el plan nuevo exista y esté activo.
            var plan =
                await _repository
                    .ObtenerPlanActivoAsync(
                        dto.IdPlan);

            if (plan is null)
            {
                return (
                    null,
                    "No se encontró el plan o se encuentra inactivo.");
            }

            // Necesitamos el ValorPrestacion para recalcular los coseguros.
            // En condiciones normales este valor siempre tiene valor,
            // pero lo validamos defensivamente.
            if (!autorizacion
                .ValorPrestacion
                .HasValue)
            {
                return (
                    null,
                    "La autorización no posee un valor de prestación válido.");
            }

            var valorPrestacion =
                autorizacion
                    .ValorPrestacion
                    .Value;

            // Recalculamos el coseguro del afiliado con el NUEVO plan.
            // El porcentaje varía según el plan seleccionado por el Auditor.
            // Fórmula: CoseguroAfiliado = ValorPrestacion × % / 100
            var coseguroAfiliado =
                CalcularCoseguroAfiliado(
                    valorPrestacion,
                    plan
                        .PorcentajeCoseguroAfiliado);

            // El resto lo paga la Obra Social.
            // Fórmula: CoseguroObraSocial = ValorPrestacion - CoseguroAfiliado
            var coseguroObraSocial =
                valorPrestacion -
                coseguroAfiliado;

            // Actualizamos el plan final de la autorización.
            // IdPlanSolicitado no cambia (es histórico: el que pidió el prestador).
            // IdPlanFinal es el que efectivamente se aplicará.
            autorizacion.IdPlanFinal =
                plan.IdPlan;

            // Actualizamos los coseguros con los valores recalculados.
            autorizacion.CoseguroAfiliado =
                coseguroAfiliado;

            autorizacion.CoseguroObraSocial =
                coseguroObraSocial;

            // El Auditor puede dejar una nota explicando el cambio.
            autorizacion.ObservacionAuditor =
                LimpiarTextoOpcional(
                    dto.ObservacionAuditor);

            // Trazabilidad: registramos al Auditor que hizo el cambio.
            autorizacion.IdUsuarioUltimaAccion =
                idUsuario;

            // Persistimos los cambios. El estado sigue "En revisión".
            await _repository
                .ActualizarAsync(
                    autorizacion);

            // Recargamos para devolver el objeto completo.
            var actualizada =
                await _repository
                    .ObtenerPorIdAsync(id);

            return (
                actualizada is null
                    ? null
                    : MapearDto(actualizada),
                null);
        }
        // ============================================================
        // MÉTODO: AnularAsync
        // ============================================================
        // Permite cancelar una solicitud que todavía está "En revisión".
        //
        // ¿Quién puede anular?
        //   - Prestador: solo puede anular sus propias solicitudes
        //   - Empleado: puede anular cualquier solicitud
        //   - Auditor y Afiliado: NO pueden anular (sin permiso)
        //
        // ¿Cuándo se usa?
        //   Típicamente cuando el prestador o la obra social decide
        //   que la solicitud fue enviada por error, o que ya no
        //   es necesaria la prestación.
        //
        // Diferencia con Rechazar:
        //   - Rechazar: lo hace el AUDITOR como decisión de la OS
        //   - Anular: lo hace el PRESTADOR/EMPLEADO como retiro voluntario
        //
        // Estado final: "Anulada" (estado terminal, no reversible)
        //
        // El motivo de anulación se agrega al campo Observaciones
        // (sin sobreescribir lo que ya había, se concatena con " | ").
        // ============================================================
        public async Task<(
    AutorizacionDto? Autorizacion,
    string? Error)>
    AnularAsync(
        int id,
        AutorizacionAnularDto dto,
        string idUsuario,
        string rol)
        {
            // Control de acceso: solo Prestador y Empleado pueden anular.
            // El Auditor usa RechazarAsync para denegar solicitudes.
            if (rol != "Prestador" &&
                rol != "Empleado")
            {
                return (
                    null,
                    "No tiene permiso para anular autorizaciones.");
            }

            // Buscamos la autorización por ID.
            var autorizacion =
                await _repository
                    .ObtenerPorIdAsync(id);

            if (autorizacion is null)
            {
                return (
                    null,
                    "No se encontró la autorización.");
            }

            // Solamente anulamos solicitudes todavía
            // pendientes de resolución.
            // Una solicitud ya "Autorizada" o "Rechazada" no puede anularse.
            if (autorizacion.Estado !=
                "En revisión")
            {
                return (
                    null,
                    "Solo se puede anular una autorización que se encuentre en revisión.");
            }

            // Si quien anula es un Prestador,
            // solamente puede anular sus propias solicitudes.
            // Un Empleado puede anular cualquiera sin esta restricción.
            if (rol == "Prestador")
            {
                var usuario =
                    await _repository
                        .ObtenerUsuarioAsync(
                            idUsuario);

                if (usuario is null)
                {
                    return (
                        null,
                        "No se encontró el usuario autenticado.");
                }

                if (!usuario.IdPrestador.HasValue)
                {
                    return (
                        null,
                        "El usuario Prestador no se encuentra vinculado con un prestador.");
                }

                // Verificación de pertenencia: el IdPrestador del usuario
                // autenticado debe coincidir con el de la autorización.
                if (usuario.IdPrestador.Value !=
                    autorizacion.IdPrestador)
                {
                    return (
                        null,
                        "El prestador no tiene permiso para anular esta autorización.");
                }
            }

            // Construimos el texto que se agregará al campo Observaciones.
            // Formato: "Anulación: <motivo_ingresado>"
            var motivo =
                dto.Motivo.Trim();

            var textoAnulacion =
                $"Anulación: {motivo}";

            // Si ya había observaciones previas, las conservamos y
            // agregamos el motivo de anulación separado por " | ".
            // Si el campo estaba vacío, simplemente ponemos el texto de anulación.
            if (string.IsNullOrWhiteSpace(
                autorizacion.Observaciones))
            {
                autorizacion.Observaciones =
                    textoAnulacion;
            }
            else
            {
                autorizacion.Observaciones =
                    $"{autorizacion.Observaciones} | " +
                    textoAnulacion;
            }

            // Cambiamos el estado a "Anulada".
            autorizacion.Estado =
                "Anulada";

            // Fecha en que se tomó la decisión de anular.
            autorizacion.FechaRespuesta =
                DateTime.Now;

            // Al anular, no hay autorización aprobada, así que
            // limpiamos las fechas de autorización y vencimiento.
            autorizacion.FechaAutorizacion =
                null;

            autorizacion
                .FechaVencimientoAutorizacion =
                null;

            // Trazabilidad: registramos quién anuló.
            autorizacion.IdUsuarioUltimaAccion =
                idUsuario;

            // Persistimos los cambios en la BD.
            await _repository
                .ActualizarAsync(
                    autorizacion);

            // Recargamos el registro actualizado para devolverlo.
            var actualizada =
                await _repository
                    .ObtenerPorIdAsync(id);

            return (
                actualizada is null
                    ? null
                    : MapearDto(actualizada),
                null);
        }


        // ============================================================
        // MÉTODO PRIVADO: ObtenerFiltrosUsuarioAsync
        // ============================================================
        // Helper que determina qué autorizaciones puede ver el usuario
        // según su rol. Devuelve una tupla con tres valores:
        //   IdAfiliado  → si no es null, filtrar por este afiliado
        //   IdPrestador → si no es null, filtrar por este prestador
        //   Error       → si no es null, hubo un problema y no se puede continuar
        //
        // Lógica por rol:
        //   Empleado / Auditor → (null, null, null)
        //     Sin restricciones: ven todas las autorizaciones del sistema.
        //
        //   Afiliado → (IdAfiliado del usuario, null, null)
        //     Solo ve sus propias autorizaciones (las que tiene como afiliado).
        //
        //   Prestador → (null, IdPrestador del usuario, null)
        //     Solo ve las autorizaciones que él generó como prestador.
        //
        // Este método centraliza la lógica de visibilidad para
        // que tanto ObtenerPaginadoAsync como ObtenerPorIdAsync
        // apliquen las mismas reglas sin duplicar código.
        // ============================================================
        private async Task<(
            int? IdAfiliado,
            int? IdPrestador,
            string? Error)>
            ObtenerFiltrosUsuarioAsync(
                string idUsuario,
                string rol)
        {
            // Empleado y Auditor tienen visibilidad total del sistema.
            // No necesitamos cargar su usuario ni aplicar filtros.
            if (rol == "Empleado" ||
                rol == "Auditor")
            {
                return (
                    null,
                    null,
                    null);
            }

            // Para Afiliado y Prestador, necesitamos saber a qué
            // entidad están vinculados en la BD.
            var usuario =
                await _repository
                    .ObtenerUsuarioAsync(
                        idUsuario);

            if (usuario is null)
            {
                return (
                    null,
                    null,
                    "No se encontró el usuario autenticado.");
            }

            // Un Afiliado solo puede ver sus propias autorizaciones.
            // Verificamos que el usuario esté vinculado a un afiliado.
            if (rol == "Afiliado")
            {
                if (!usuario
                    .IdAfiliado
                    .HasValue)
                {
                    return (
                        null,
                        null,
                        "El usuario no está vinculado con un afiliado.");
                }

                // Devolvemos el IdAfiliado para que el repositorio
                // filtre solo las autorizaciones de este afiliado.
                return (
                    usuario
                        .IdAfiliado
                        .Value,
                    null,
                    null);
            }

            // Un Prestador solo puede ver las autorizaciones que él generó.
            // Verificamos que el usuario esté vinculado a un prestador.
            if (rol == "Prestador")
            {
                if (!usuario
                    .IdPrestador
                    .HasValue)
                {
                    return (
                        null,
                        null,
                        "El usuario no está vinculado con un prestador.");
                }

                // Devolvemos el IdPrestador para filtrar en el repositorio.
                return (
                    null,
                    usuario
                        .IdPrestador
                        .Value,
                    null);
            }

            // Si el rol no está contemplado, error de configuración.
            return (
                null,
                null,
                "El rol no tiene acceso a las autorizaciones.");
        }

        // ============================================================
        // MÉTODO PRIVADO ESTÁTICO: ValidarPresupuesto
        // ============================================================
        // Valida que el campo ImportePresupuesto sea coherente con
        // el tipo de prestación (EsPorPresupuesto).
        //
        // Hay dos tipos de prestaciones:
        //
        //   EsPorPresupuesto = TRUE:
        //     La prestación no tiene un precio fijo (ej. cirugías
        //     que varían según el caso). El prestador debe presentar
        //     un presupuesto con el importe real. En este caso,
        //     ImportePresupuesto es OBLIGATORIO y debe ser > 0.
        //     ADEMÁS, estas prestaciones SIEMPRE van al Auditor
        //     (nunca se autorizan automáticamente).
        //
        //   EsPorPresupuesto = FALSE:
        //     La prestación tiene precio fijo (ImporteBase en la BD).
        //     El valor se calcula como ImporteBase × Cantidad.
        //     En este caso, importar un presupuesto es un ERROR.
        //
        // Retorna: null si todo está bien, o el mensaje de error.
        // ============================================================
        private static string?
            ValidarPresupuesto(
                Prestacion prestacion,
                AutorizacionItemCreateDto item)
        {
            // Caso 1: Es por presupuesto pero no vino el importe (o es 0).
            // Error: el importe es obligatorio y debe ser positivo.
            if (prestacion
                    .EsPorPresupuesto &&
                (!item
                    .ImportePresupuesto
                    .HasValue ||
                 item
                    .ImportePresupuesto
                    .Value <= 0))
            {
                return
                    $"La prestación {prestacion.Codigo} - {prestacion.Descripcion} requiere un presupuesto mayor que cero.";
            }

            // Caso 2: NO es por presupuesto pero vino un importe de presupuesto.
            // Error: no debería mandarse un presupuesto para esta prestación.
            if (!prestacion
                    .EsPorPresupuesto &&
                item
                    .ImportePresupuesto
                    .HasValue)
            {
                return
                    $"La prestación {prestacion.Codigo} - {prestacion.Descripcion} no es por presupuesto. No debe informar un importe presupuestado.";
            }

            // Todo coherente, no hay error.
            return null;
        }

        // ============================================================
        // MÉTODO PRIVADO ESTÁTICO: CalcularValorPrestacion
        // ============================================================
        // Determina el valor económico total de una prestación.
        //
        // Existen dos modalidades de cálculo:
        //
        //   EsPorPresupuesto = TRUE:
        //     El valor es directamente el ImportePresupuesto ingresado
        //     por el prestador. No hay multiplicación por cantidad
        //     (el presupuesto ya incluye todo).
        //     El "!" después de ImportePresupuesto! indica que estamos
        //     seguros de que no es null (lo validamos antes con ValidarPresupuesto).
        //
        //   EsPorPresupuesto = FALSE:
        //     Precio fijo. Se calcula: ImporteBase × Cantidad.
        //     Ejemplo: consulta médica = $5.000, cantidad=2 → valor=$10.000
        //
        // En ambos casos se redondea al peso más cercano.
        // ============================================================
        private static decimal
            CalcularValorPrestacion(
                Prestacion prestacion,
                AutorizacionItemCreateDto item)
        {
            // Si es por presupuesto, el valor es el importe presentado.
            if (prestacion
                .EsPorPresupuesto)
            {
                return RedondearPesos(
                    item
                        .ImportePresupuesto!
                        .Value);
            }

            // Si tiene precio fijo, calculamos: precio unitario × cantidad.
            return RedondearPesos(
                prestacion.ImporteBase *
                item.Cantidad);
        }

        // ============================================================
        // MÉTODO PRIVADO ESTÁTICO: CalcularCoseguroAfiliado
        // ============================================================
        // Calcula cuánto le corresponde pagar al afiliado (coseguro).
        //
        // Fórmula:
        //   CoseguroAfiliado = ValorPrestacion × PorcentajeCoseguroAfiliado / 100
        //
        // Ejemplo:
        //   ValorPrestacion = $10.000
        //   PorcentajeCoseguroAfiliado = 30 (= 30%)
        //   CoseguroAfiliado = $10.000 × 30 / 100 = $3.000
        //
        // El 100m es un literal decimal (la "m" indica que es decimal,
        // no double ni float) para evitar errores de redondeo.
        //
        // El CoseguroObraSocial se calcula afuera como:
        //   CoseguroObraSocial = ValorPrestacion - CoseguroAfiliado = $7.000
        // ============================================================
        private static decimal
            CalcularCoseguroAfiliado(
                decimal valorPrestacion,
                int porcentajeAfiliado)
        {
            var importe =
                valorPrestacion *
                porcentajeAfiliado /
                100m;

            // Redondeamos al peso más cercano para evitar centavos.
            return RedondearPesos(
                importe);
        }

        // ============================================================
        // MÉTODO PRIVADO ESTÁTICO: RedondearPesos
        // ============================================================
        // Redondea un importe decimal a 0 decimales (sin centavos),
        // usando el redondeo "Alejarse de cero" (AwayFromZero).
        //
        // MidpointRounding.AwayFromZero significa:
        //   $2.5 → $3  (redondea hacia arriba en el punto medio)
        //   $2.4 → $2  (redondea hacia abajo)
        //   $2.6 → $3  (redondea hacia arriba)
        //
        // Se usa en todas partes del servicio para garantizar que
        // los montos siempre sean números enteros de pesos argentinos.
        // ============================================================
        private static decimal
            RedondearPesos(
                decimal valor)
        {
            return Math.Round(
                valor,
                0,                       // 0 decimales = redondear a pesos enteros
                MidpointRounding
                    .AwayFromZero);      // en caso de 0.5, redondear hacia arriba
        }

        // ============================================================
        // MÉTODO PRIVADO ESTÁTICO: PuedeAutorizarAutomaticamente
        // ============================================================
        // CORAZÓN DE LA LÓGICA DE NEGOCIO: decide si una prestación
        // puede autorizarse sin intervención del Auditor.
        //
        // REGLA DEL TOPE ANUAL:
        //   Cada prestación puede tener un límite anual de uso
        //   (Prestacion.TopeAnual). Por ejemplo: "radiografías: 4 por año".
        //
        //   Si el afiliado ya usó 2 radiografías este año (usoAnual=2)
        //   y solicita 2 más (cantidadSolicitada=2):
        //     totalLuegoDeAutorizar = 2 + 2 = 4
        //     4 ≤ TopeAnual(4) → TRUE → se autoriza automáticamente
        //
        //   Si pide 3 más: 2 + 3 = 5 > 4 → FALSE → va al Auditor
        //
        // REGLA DEL PRESUPUESTO:
        //   Si EsPorPresupuesto=true → SIEMPRE va al Auditor.
        //   El Auditor debe revisar el presupuesto presentado.
        //   No importa el tope anual.
        //
        // REGLA DEL TOPE INDEFINIDO:
        //   Si TopeAnual=0 (o negativo) → no hay tope configurado.
        //   En este caso NO se autoriza automáticamente (por seguridad:
        //   sin regla definida, el Auditor debe intervenir).
        //
        // Retorna: true = autorizar ahora / false = enviar al Auditor
        // ============================================================
        private static bool
            PuedeAutorizarAutomaticamente(
                Prestacion prestacion,
                int usoAnual,
                int cantidadSolicitada)
        {
            // Regla 1: Si es por presupuesto → NUNCA automática.
            // El Auditor siempre debe revisar los presupuestos.
            if (prestacion.EsPorPresupuesto)
            {
                return false;
            }

            // Regla 2: Si no hay tope configurado → NO automática.
            // TopeAnual=0 significa "sin límite definido", y en ese
            // caso preferimos que el Auditor decida (política conservadora).
            if (prestacion.TopeAnual <= 0)
            {
                return false;
            }

            // Regla 3 (TOPE ANUAL): calculamos el total acumulado
            // si autorizamos esta solicitud.
            // usoAnual     = cuántas veces el afiliado YA usó esta prestación este año
            // cantidadSolicitada = cuántas unidades está solicitando ahora
            var totalLuegoDeAutorizar =
                usoAnual +
                cantidadSolicitada;

            // Si el total no supera el tope → autorización automática.
            // Si lo supera (aunque sea en 1 unidad) → va al Auditor.
            return totalLuegoDeAutorizar <=
                prestacion.TopeAnual;
        }

        // ============================================================
        // MÉTODO PRIVADO ESTÁTICO: LimpiarTextoOpcional
        // ============================================================
        // Helper para normalizar campos de texto opcionales.
        //
        // Comportamiento:
        //   - Si el texto es null, vacío o solo espacios → devuelve null
        //   - Si tiene contenido real → devuelve el texto sin espacios
        //     al inicio ni al final (.Trim())
        //
        // Se usa para campos como DetalleSolicitud, Observaciones,
        // ObservacionAuditor, etc., donde el frontend puede mandar
        // una cadena vacía en lugar de null, y queremos guardar null
        // en la BD en ese caso (no una cadena vacía).
        // ============================================================
        private static string?
            LimpiarTextoOpcional(
                string? texto)
        {
            return string
                .IsNullOrWhiteSpace(texto)
                    ? null
                    : texto.Trim();
        }

        // ============================================================
        // MÉTODO PRIVADO ESTÁTICO: MapearResumenDto
        // ============================================================
        // Convierte un objeto Autorizacion (modelo de BD/dominio) al
        // DTO de resumen AutorizacionResumenDto (datos para la lista).
        //
        // ¿Por qué existe un DTO separado para el resumen?
        //   Al listar autorizaciones (paginado), no necesitamos todos
        //   los campos. Devolver menos datos hace la API más eficiente.
        //   AutorizacionResumenDto incluye solo los campos esenciales
        //   para mostrar una fila en una tabla: número, afiliado,
        //   prestador, prestación, estado, fecha.
        //
        // El nombre del afiliado se arma como "Apellido, Nombre"
        // (formato apellido primero, separado por coma).
        //
        // Nota: "Afiliado", "Prestador" y "Prestacion" son propiedades
        // de navegación de Entity Framework (relaciones cargadas
        // con Include() en el repositorio).
        // ============================================================
        private static
            AutorizacionResumenDto
            MapearResumenDto(
                Autorizacion autorizacion)
        {
            return new
                AutorizacionResumenDto
            {
                IdAutorizacion =
                    autorizacion.IdAutorizacion,

                // Formato: "SOL-2025-000042"
                NumeroSolicitud =
                    autorizacion.NumeroSolicitud,

                // Formato: "AUT-2025-000042" (solo si fue autorizada)
                NumeroAutorizacion =
                    autorizacion.NumeroAutorizacion,

                IdAfiliado =
                    autorizacion.IdAfiliado,

                NumeroAfiliado =
                    autorizacion
                        .Afiliado
                        .NumeroAfiliado,

                // Formato: "García, Juan Carlos"
                NombreAfiliado =
                    $"{autorizacion.Afiliado.Apellido}, " +
                    $"{autorizacion.Afiliado.Nombre}",

                IdPrestador =
                    autorizacion.IdPrestador,

                NombrePrestador =
                    autorizacion
                        .Prestador
                        .Nombre,

                IdPrestacion =
                    autorizacion.IdPrestacion,

                CodigoPrestacion =
                    autorizacion
                        .Prestacion
                        .Codigo,

                DescripcionPrestacion =
                    autorizacion
                        .Prestacion
                        .Descripcion,

                Cantidad =
                    autorizacion.Cantidad,

                FechaSolicitud =
                    autorizacion.FechaSolicitud,

                // Estado: "En revisión", "Autorizada", "Rechazada",
                //         "Anulada" o "Pendiente de ampliación"
                Estado =
                    autorizacion.Estado,

                EsUrgente =
                    autorizacion.EsUrgente
            };
        }

        // ============================================================
        // MÉTODO PRIVADO ESTÁTICO: MapearDto
        // ============================================================
        // Convierte el modelo Autorizacion al DTO completo
        // AutorizacionDto, que incluye TODOS los campos detallados.
        //
        // Se usa cuando se consulta una autorización individual
        // (ObtenerPorIdAsync) o después de crear/autorizar/rechazar
        // (para devolver el estado actualizado completo).
        //
        // Campos calculados adicionales (no están en la BD):
        //   FechaVencimientoAplicable → la fecha de vencimiento relevante
        //     según el estado actual (ver ObtenerFechaVencimientoAplicable)
        //   EstaVencida → true si la fecha aplicable ya pasó
        //
        // NombreUsuarioSolicitante y NombreUsuarioUltimaAccion se
        // obtienen del helper ObtenerNombreUsuario.
        // ============================================================
        private static AutorizacionDto
    MapearDto(
        Autorizacion autorizacion)
        {
            // Calculamos la fecha de vencimiento que aplica al estado actual.
            // Si está "Autorizada" → usa FechaVencimientoAutorizacion
            // Si está "En revisión" → usa FechaVencimientoSolicitud
            // Si está "Rechazada"/"Anulada" → null (no hay vencimiento)
            var fechaVencimientoAplicable =
                ObtenerFechaVencimientoAplicable(
                    autorizacion);

            // EstaVencida = true si la fecha aplicable ya pasó hoy.
            // Esto permite que el frontend muestre un badge de "Vencida".
            // Se compara .Date para ignorar la hora (solo importa el día).
            var estaVencida =
                fechaVencimientoAplicable.HasValue &&
                fechaVencimientoAplicable.Value.Date <
                DateTime.Today;

            return new AutorizacionDto
            {
                IdAutorizacion =
                    autorizacion.IdAutorizacion,

                NumeroSolicitud =
                    autorizacion.NumeroSolicitud,

                NumeroAutorizacion =
                    autorizacion.NumeroAutorizacion,

                IdAfiliado =
                    autorizacion.IdAfiliado,

                NumeroAfiliado =
                    autorizacion
                        .Afiliado
                        .NumeroAfiliado,

                NombreAfiliado =
                    $"{autorizacion.Afiliado.Apellido}, " +
                    $"{autorizacion.Afiliado.Nombre}",

                IdPlanSolicitado =
                    autorizacion.IdPlanSolicitado,

                CodigoPlanSolicitado =
                    autorizacion
                        .PlanSolicitado
                        ?.Codigo,

                NombrePlanSolicitado =
                    autorizacion
                        .PlanSolicitado
                        ?.Nombre,

                IdPlanFinal =
                    autorizacion.IdPlanFinal,

                CodigoPlanFinal =
                    autorizacion
                        .PlanFinal
                        ?.Codigo,

                NombrePlanFinal =
                    autorizacion
                        .PlanFinal
                        ?.Nombre,

                IdCie10 =
                    autorizacion.IdCie10,

                CodigoCie10 =
                    autorizacion
                        .Cie10
                        ?.Codigo,

                DescripcionCie10 =
                    autorizacion
                        .Cie10
                        ?.Descripcion,

                DetalleSolicitud =
                    autorizacion.DetalleSolicitud,

                ObservacionAuditor =
                    autorizacion.ObservacionAuditor,

                Observaciones =
                    autorizacion.Observaciones,

                IdPrestador =
                    autorizacion.IdPrestador,

                CodigoPrestador =
                    autorizacion
                        .Prestador
                        .Codigo,

                NombrePrestador =
                    autorizacion
                        .Prestador
                        .Nombre,

                IdInstitucion =
                    autorizacion.IdInstitucion,

                CodigoInstitucion =
                    autorizacion
                        .Institucion
                        ?.Codigo,

                NombreInstitucion =
                    autorizacion
                        .Institucion
                        ?.Nombre,

                IdPrestacion =
                    autorizacion.IdPrestacion,

                CodigoPrestacion =
                    autorizacion
                        .Prestacion
                        .Codigo,

                DescripcionPrestacion =
                    autorizacion
                        .Prestacion
                        .Descripcion,

                Cantidad =
                    autorizacion.Cantidad,

                EsPorPresupuesto =
                    autorizacion.EsPorPresupuesto,

                ImportePresupuesto =
                    autorizacion.ImportePresupuesto,

                ValorPrestacion =
                    autorizacion.ValorPrestacion,

                CoseguroAfiliado =
                    autorizacion.CoseguroAfiliado,

                CoseguroObraSocial =
                    autorizacion.CoseguroObraSocial,

                FechaSolicitud =
                    autorizacion.FechaSolicitud,

                FechaAutorizacion =
                    autorizacion.FechaAutorizacion,

                FechaRespuesta =
                    autorizacion.FechaRespuesta,

                FechaVencimientoSolicitud =
                    autorizacion
                        .FechaVencimientoSolicitud,

                FechaVencimientoAutorizacion =
                    autorizacion
                        .FechaVencimientoAutorizacion,

                FechaVencimientoAplicable =
                    fechaVencimientoAplicable,

                EstaVencida =
                    estaVencida,

                Estado =
                    autorizacion.Estado,

                EsUrgente =
                    autorizacion.EsUrgente,

                IdUsuarioSolicitante =
                    autorizacion
                        .IdUsuarioSolicitante,

                NombreUsuarioSolicitante =
                    ObtenerNombreUsuario(
                        autorizacion
                            .UsuarioSolicitante),

                IdUsuarioUltimaAccion =
                    autorizacion
                        .IdUsuarioUltimaAccion,

                NombreUsuarioUltimaAccion =
                    ObtenerNombreUsuario(
                        autorizacion
                            .UsuarioUltimaAccion)
            };
        }

        // ============================================================
        // MÉTODO PRIVADO ESTÁTICO: ObtenerFechaVencimientoAplicable
        // ============================================================
        // Determina cuál es la fecha de vencimiento relevante
        // para el estado actual de la autorización.
        //
        // Existen DOS fechas de vencimiento en el modelo:
        //   FechaVencimientoSolicitud    → cuando vence el plazo para
        //                                  que el Auditor resuelva
        //   FechaVencimientoAutorizacion → cuando vence la autorización
        //                                  para ser utilizada por el prestador
        //
        // Lógica:
        //   "Autorizada"               → la fecha que importa es la de
        //                                autorización (tiene 30 días para usarla)
        //   "En revisión" /
        //   "Pendiente de ampliación"  → la fecha que importa es la de
        //                                la solicitud (el Auditor tiene 30 días
        //                                para resolver)
        //   "Rechazada" / "Anulada"    → son estados finales, no tienen
        //                                fecha de vencimiento aplicable
        // ============================================================
        private static DateTime?
    ObtenerFechaVencimientoAplicable(
        Autorizacion autorizacion)
        {
            // Si fue autorizada, el prestador tiene hasta
            // FechaVencimientoAutorizacion para realizar la prestación.
            if (autorizacion.Estado ==
                "Autorizada")
            {
                return autorizacion
                    .FechaVencimientoAutorizacion;
            }

            // Si está pendiente de resolución, el límite es el
            // vencimiento de la solicitud. Aplica para ambos estados
            // en los que la solicitud aún no tiene respuesta definitiva.
            if (autorizacion.Estado ==
                    "En revisión" ||
                autorizacion.Estado ==
                    "Pendiente de ampliación")
            {
                return autorizacion
                    .FechaVencimientoSolicitud;
            }

            // Rechazada y Anulada ya son
            // decisiones finales. No hay vencimiento aplicable.
            // El frontend puede usar este null para no mostrar ninguna fecha.
            return null;
        }

        // ============================================================
        // MÉTODO PRIVADO ESTÁTICO: ObtenerNombreUsuario
        // ============================================================
        // Helper que formatea el nombre completo de un usuario del sistema
        // (ApplicationUser es la entidad de ASP.NET Core Identity).
        //
        // Formato: "Apellido, Nombre"
        // Ejemplo: "Rodríguez, María Laura"
        //
        // Acepta null para manejar de forma segura el caso en que la
        // propiedad de navegación no está cargada (devuelve null
        // en lugar de lanzar NullReferenceException).
        // ============================================================
        private static string?
            ObtenerNombreUsuario(
                ApplicationUser? usuario)
        {
            // Si no hay usuario cargado, devolvemos null
            // (el frontend mostrará vacío o "desconocido").
            if (usuario is null)
            {
                return null;
            }

            // Formato estándar "Apellido, Nombre" (igual que NombreAfiliado).
            return
                $"{usuario.Apellido}, " +
                $"{usuario.Nombre}";
        }
    }
}
