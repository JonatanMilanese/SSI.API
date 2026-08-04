// ============================================================
// PlanService.cs
// Servicio de lógica de negocio para la entidad Plan.
//
// Un Plan es el NIVEL DE COBERTURA MÉDICA que ofrece la obra social.
// Los afiliados están adheridos a uno o más planes, y cada plan
// determina cuánto paga el afiliado por cada prestación (coseguro).
//
// Propiedades clave de un Plan:
//   - Codigo:                    identificador alfanumérico único (ej: "PLAN-A", "PMO")
//   - Nombre:                    nombre descriptivo del plan (ej: "Plan Básico", "Plan Plus")
//   - Descripcion:               descripción detallada de las coberturas incluidas
//   - PorcentajeCoseguroAfiliado: porcentaje del importe que paga el afiliado de su bolsillo.
//                                 Ej: 30 significa que el afiliado paga el 30% del ImporteBase
//                                 de cada prestación. La obra social paga el 70% restante.
//                                 0 = el afiliado no paga nada (cobertura total).
//                                 100 = el afiliado paga todo (sin subsidio de la obra social).
//   - FechaVigenciaDesde:        fecha desde la cual el plan tiene validez (nullable)
//   - FechaVigenciaHasta:        fecha hasta la cual el plan tiene validez (nullable)
//                                 Estas fechas delimitan el período en que los afiliados
//                                 pueden usar el plan para solicitar autorizaciones.
//
// Relación con otras entidades:
//   - AfiliadoPlan: tabla intermedia que vincula a los Afiliados con los Planes
//     a los que están adheridos. Un afiliado puede tener múltiples planes
//     (ej: plan familiar + plan complementario de AMH).
//
// FÓRMULA DE COSEGURO:
//   Monto que paga el afiliado = ImporteBase (Prestacion) * PorcentajeCoseguroAfiliado (Plan) / 100
//   Ej: Consulta médica = $5000 ImporteBase, Plan con 30% coseguro -> el afiliado paga $1500.
//
// Este servicio implementa IPlanService y solo llama al repositorio.
// NUNCA accede a la base de datos directamente.
// ============================================================

using SSI.API.DTOs.Common;
using SSI.API.DTOs.Planes;
using SSI.API.Interfaces;
using SSI.API.Models;

namespace SSI.API.Services
{
    // Implementa IPlanService (contrato definido en Interfaces/).
    // Registrado en Program.cs con AddScoped para inyección de dependencias.
    public class PlanService : IPlanService
    {
        // Repositorio de planes inyectado por constructor (Dependency Injection).
        // Usar la interfaz IPlanRepository desacopla el servicio de la
        // implementación concreta de acceso a datos, permitiendo tests con mocks.
        private readonly IPlanRepository _repository;

        // Constructor: el contenedor de DI de ASP.NET Core provee
        // la implementación concreta de IPlanRepository al crear el servicio.
        public PlanService(IPlanRepository repository)
        {
            _repository = repository;
        }

        // ------------------------------------------------------------
        // ObtenerPaginadoAsync
        // ------------------------------------------------------------
        // Devuelve una página de planes con soporte de búsqueda
        // y filtrado por estado activo/inactivo.
        //
        // Parámetros:
        //   pagina           - número de página solicitada (1-based)
        //   tamanioPagina    - registros por página (1-100; fuera de rango se corrige)
        //   buscar           - texto libre para filtrar por nombre/código (nullable)
        //   incluirInactivos - si true, incluye planes con EsActivo=false
        //
        // Retorna: PagedResponseDto<PlanDto> con la lista de planes y
        // metadatos de paginación (página actual, total de páginas, etc.)
        public async Task<PagedResponseDto<PlanDto>>
            ObtenerPaginadoAsync(
                int pagina,
                int tamanioPagina,
                string? buscar,
                bool incluirInactivos)
        {
            // Corrección de la página: valores menores a 1 se normalizan a 1.
            pagina = pagina < 1 ? 1 : pagina;

            // Switch expression para limitar el tamaño de página entre 1 y 100.
            // Protege contra valores inválidos o ataques que soliciten toda la tabla.
            tamanioPagina = tamanioPagina switch
            {
                < 1 => 10,
                > 100 => 100,
                _ => tamanioPagina
            };

            // Delega la consulta paginada al repositorio.
            // El repositorio aplica Skip/Take (o OFFSET/FETCH) y los filtros en la BD.
            var resultado =
                await _repository.ObtenerPaginadoAsync(
                    pagina,
                    tamanioPagina,
                    buscar,
                    incluirInactivos);

            // Cálculo del total de páginas con redondeo hacia arriba (Math.Ceiling).
            // Ejemplo: 15 planes / 10 por página = 1.5 -> 2 páginas.
            // Si no hay planes, totalPaginas = 0 (evita división por cero).
            var totalPaginas = resultado.TotalRegistros == 0
                ? 0
                : (int)Math.Ceiling(
                    resultado.TotalRegistros /
                    (double)tamanioPagina);

            // Construye el DTO de respuesta paginada.
            // Los items se convierten de Plan (entidad de dominio) a PlanDto
            // usando LINQ Select + MapearDto. La entidad nunca se expone directamente.
            return new PagedResponseDto<PlanDto>
            {
                Items = resultado.Items
                    .Select(MapearDto)
                    .ToList(),

                PaginaActual = pagina,
                TamanioPagina = tamanioPagina,
                TotalRegistros = resultado.TotalRegistros,
                TotalPaginas = totalPaginas
            };
        }

        // ------------------------------------------------------------
        // ObtenerPorIdAsync
        // ------------------------------------------------------------
        // Busca un plan por su ID primario (IdPlan).
        //
        // Retorna:
        //   PlanDto  - si se encontró el plan (mapeado a DTO)
        //   null     - si no existe plan con ese ID
        //              (el controlador devuelve 404 Not Found al cliente)
        public async Task<PlanDto?> ObtenerPorIdAsync(int id)
        {
            var plan = await _repository.ObtenerPorIdAsync(id);

            // Si el repositorio devuelve null (no existe), retorna null.
            // Si existe, convierte la entidad al DTO antes de retornar.
            return plan is null
                ? null
                : MapearDto(plan);
        }

        // ------------------------------------------------------------
        // CrearAsync — RESULT PATTERN
        // ------------------------------------------------------------
        // Crea un nuevo plan de cobertura en el sistema.
        //
        // RESULT PATTERN: retorna una tupla en lugar de lanzar excepciones
        // para los errores de validación de negocio:
        //   - Plan:  DTO del plan creado (null si hubo error)
        //   - Error: mensaje de error (null si el proceso fue exitoso)
        //
        // Ventajas del Result Pattern vs excepciones:
        //   - Los errores de negocio son flujo normal, no eventos excepcionales.
        //   - El controlador puede manejar errores sin bloque try/catch.
        //   - Más performante (sin overhead de generación de stack trace).
        //
        // Recibe: PlanCreateDto — DTO específico para la operación de creación.
        //   Solo contiene los campos que el cliente debe proveer al crear un plan.
        public async Task<(PlanDto? Plan, string? Error)>
            CrearAsync(PlanCreateDto dto)
        {
            // VALIDACIÓN 1: Coherencia de fechas de vigencia.
            // Delega la validación a ValidarFechas (método privado reutilizable).
            // FechaVigenciaHasta no puede ser anterior a FechaVigenciaDesde,
            // porque el plan no puede vencer antes de empezar a tener vigencia.
            var validacionFecha =
                ValidarFechas(
                    dto.FechaVigenciaDesde,
                    dto.FechaVigenciaHasta);

            if (validacionFecha is not null)
            {
                return (null, validacionFecha);
            }

            // Sanitización del código antes de la validación de unicidad.
            var codigo = dto.Codigo.Trim();

            // VALIDACIÓN 2: El código del plan debe ser único en el sistema.
            // El código es el identificador de negocio (ej: "PMO", "PLAN-PLUS"),
            // distinto del IdPlan que es la PK técnica autoincremental.
            if (await _repository.ExisteCodigoAsync(codigo))
            {
                return (
                    null,
                    "Ya existe un plan con ese código.");
            }

            // CONSTRUCCIÓN DE LA ENTIDAD: se arma el objeto de dominio Plan
            // con los valores del DTO de entrada.
            var plan = new Plan
            {
                Codigo = codigo,
                Nombre = dto.Nombre.Trim(),
                Descripcion = dto.Descripcion.Trim(),
                EsActivo = dto.EsActivo,
                // Fechas de vigencia nullable: un plan puede no tener
                // fecha de inicio o fin definidas explícitamente.
                FechaVigenciaDesde = dto.FechaVigenciaDesde,
                FechaVigenciaHasta = dto.FechaVigenciaHasta,
                // PorcentajeCoseguroAfiliado: porcentaje entre 0 y 100.
                // Define el costo proporcional que paga el afiliado por cada prestación.
                // Ejemplo: 20 = el afiliado paga el 20% del ImporteBase de la prestación.
                // Este porcentaje se usa en el cálculo del monto del coseguro al emitir
                // una autorización médica.
                PorcentajeCoseguroAfiliado =
                    dto.PorcentajeCoseguroAfiliado
            };

            // Persiste el nuevo plan en la BD a través del repositorio.
            await _repository.CrearAsync(plan);

            // Éxito: retorna el DTO del plan creado con Error = null.
            return (MapearDto(plan), null);
        }

        // ------------------------------------------------------------
        // ActualizarAsync — RESULT PATTERN
        // ------------------------------------------------------------
        // Modifica los datos de un plan existente.
        //
        // Errores posibles:
        //   - Plan no encontrado (id inexistente en la BD)
        //   - Fechas de vigencia incoherentes (FechaHasta < FechaDesde)
        //   - Código duplicado con otro plan diferente
        //
        // Recibe: id del plan a modificar + PlanUpdateDto
        //   (mismo conjunto de campos que PlanCreateDto para los planes,
        //   ya que no tienen campos de auditoría propios como FechaBaja).
        public async Task<(PlanDto? Plan, string? Error)>
            ActualizarAsync(
                int id,
                PlanUpdateDto dto)
        {
            // PASO 1: Verificar que el plan existe antes de modificarlo.
            // La entidad cargada queda rastreada por EF Core (tracked entity),
            // de modo que los cambios de propiedades se detecten automáticamente.
            var plan = await _repository.ObtenerPorIdAsync(id);

            if (plan is null)
            {
                return (null, "No se encontró el plan.");
            }

            // VALIDACIÓN 1: Coherencia de fechas de vigencia.
            // Se valida ANTES de verificar el código duplicado porque la
            // validación de fechas no requiere acceso a la BD.
            var validacionFecha =
                ValidarFechas(
                    dto.FechaVigenciaDesde,
                    dto.FechaVigenciaHasta);

            if (validacionFecha is not null)
            {
                return (null, validacionFecha);
            }

            var codigo = dto.Codigo.Trim();

            // VALIDACIÓN 2: Unicidad del código excluyendo el propio registro.
            // El 'id' como segundo parámetro le dice al repositorio que ignore
            // este plan al verificar duplicados. Sin esto, actualizar un plan
            // con el mismo código que ya tenía lo reportaría como duplicado de sí mismo.
            if (await _repository.ExisteCodigoAsync(
                codigo,
                id))
            {
                return (
                    null,
                    "Ya existe otro plan con ese código.");
            }

            // ACTUALIZACIÓN DE CAMPOS: se sobreescriben las propiedades de la
            // entidad rastreada por EF Core con los valores del DTO.
            plan.Codigo = codigo;
            plan.Nombre = dto.Nombre.Trim();
            plan.Descripcion = dto.Descripcion.Trim();
            plan.EsActivo = dto.EsActivo;
            plan.FechaVigenciaDesde =
                dto.FechaVigenciaDesde;
            plan.FechaVigenciaHasta =
                dto.FechaVigenciaHasta;
            // Actualización del porcentaje de coseguro: si cambia el plan
            // (ej: la obra social renegocia condiciones), el nuevo porcentaje
            // se aplica a partir de ahora en las nuevas autorizaciones.
            plan.PorcentajeCoseguroAfiliado =
                dto.PorcentajeCoseguroAfiliado;

            // Persiste los cambios mediante el repositorio (ejecuta UPDATE en la BD).
            await _repository.ActualizarAsync(plan);

            return (MapearDto(plan), null);
        }

        // ------------------------------------------------------------
        // EliminarAsync — BAJA LÓGICA (Soft Delete)
        // ------------------------------------------------------------
        // Desactiva un plan del sistema. NO realiza DELETE físico.
        //
        // POR QUÉ SOFT DELETE EN PLANES:
        // Un plan puede estar referenciado en:
        //   - AfiliadoPlan: afiliados actualmente adheridos al plan
        //   - Autorizaciones históricas emitidas bajo ese plan
        // Un DELETE físico rompería estas relaciones y el historial.
        // Con soft delete (EsActivo=false) el plan deja de estar disponible
        // para nuevas adhesiones, pero el historial permanece intacto.
        //
        // EFECTO EN EL SISTEMA:
        // Un plan inactivo no aparece en el selector de planes al adherir
        // nuevos afiliados. Los afiliados ya adheridos al plan mantienen
        // su relación histórica para consulta, pero típicamente se les
        // migra a un plan activo.
        //
        // Retorna (bool Exito, string? Error):
        //   (true, null)     -> baja lógica realizada exitosamente
        //   (false, mensaje) -> error: no encontrado o ya inactivo
        public async Task<(bool Exito, string? Error)>
            EliminarAsync(int id)
        {
            var plan = await _repository.ObtenerPorIdAsync(id);

            // Si no existe el plan con ese ID, se informa error.
            if (plan is null)
            {
                return (false, "No se encontró el plan.");
            }

            // VALIDACIÓN DE IDEMPOTENCIA: si el plan ya está inactivo,
            // no tiene sentido darlo de baja nuevamente. Se retorna error
            // descriptivo para informar al usuario del estado actual.
            if (!plan.EsActivo)
            {
                return (
                    false,
                    "El plan ya se encuentra inactivo.");
            }

            // BajaLogicaAsync en el repositorio implementa el soft delete:
            // setea EsActivo=false y persiste el cambio en la BD.
            // No se ejecuta ningún DELETE FROM sobre la tabla de Planes.
            await _repository.BajaLogicaAsync(plan);

            return (true, null);
        }

        // ------------------------------------------------------------
        // ValidarFechas (método privado de validación)
        // ------------------------------------------------------------
        // Valida la coherencia temporal entre las fechas de vigencia del plan.
        // Se usa tanto en CrearAsync como en ActualizarAsync (código reutilizable).
        //
        // REGLA DE NEGOCIO:
        // Si ambas fechas están informadas, FechaVigenciaHasta debe ser
        // mayor o igual a FechaVigenciaDesde. Un plan no puede vencer antes
        // de entrar en vigencia.
        //
        // Retorna:
        //   null   -> las fechas son coherentes (o alguna no está informada)
        //   string -> mensaje de error si FechaHasta < FechaDesde
        //
        // Es private static porque no modifica ni accede al estado de la instancia.
        private static string? ValidarFechas(
            DateTime? desde,
            DateTime? hasta)
        {
            // La validación solo aplica si AMBAS fechas tienen valor.
            // Si alguna es null (fecha sin definir), la validación no aplica.
            if (desde.HasValue &&
                hasta.HasValue &&
                hasta.Value.Date < desde.Value.Date)
            {
                return "La fecha de vigencia hasta no puede ser anterior a la fecha de vigencia desde.";
            }

            // null = sin errores, las fechas son válidas.
            return null;
        }

        // ------------------------------------------------------------
        // MapearDto (método privado de mapeo)
        // ------------------------------------------------------------
        // Convierte la entidad de dominio Plan (Model/EF Core)
        // en un PlanDto (DTO de salida) para la respuesta de la API.
        //
        // RAZÓN DEL MAPEO:
        // La entidad Plan puede tener colecciones de navegación de EF Core
        // (ej: ICollection<AfiliadoPlan>) que causarían ciclos de serialización
        // JSON infinitos. El DTO rompe ese ciclo exponiendo solo los campos planos.
        // También aisla el contrato de la API de los cambios internos del modelo.
        //
        // private static: no necesita estado de la instancia ni el repositorio.
        // Se invoca desde todos los métodos públicos que retornan datos de planes.
        private static PlanDto MapearDto(Plan plan)
        {
            return new PlanDto
            {
                IdPlan = plan.IdPlan,
                Codigo = plan.Codigo,
                Nombre = plan.Nombre,
                Descripcion = plan.Descripcion,
                EsActivo = plan.EsActivo,
                // Fechas de vigencia expuestas tal cual (pueden ser null).
                // El frontend las usa para mostrar si el plan está vigente actualmente.
                FechaVigenciaDesde =
                    plan.FechaVigenciaDesde,
                FechaVigenciaHasta =
                    plan.FechaVigenciaHasta,
                // El porcentaje de coseguro es información clave para el afiliado:
                // le permite saber cuánto pagará de su bolsillo por cada prestación.
                PorcentajeCoseguroAfiliado =
                    plan.PorcentajeCoseguroAfiliado
            };
        }
    }
}
