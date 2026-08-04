using SSI.API.DTOs.AfiliadosPlanes;
using SSI.API.DTOs.Common;
using SSI.API.Interfaces;
using SSI.API.Models;

// AfiliadoPlan: tabla de vinculación entre un Afiliado y un Plan de cobertura.
// Un mismo afiliado puede estar en varios planes a lo largo del tiempo,
// pero cada vigencia se representa con una fila distinta: FechaAlta indica
// desde cuándo pertenece al plan y FechaBaja indica hasta cuándo (null = aún vigente).
// El campo EsActivo sigue el patrón de soft delete de todo el sistema.
// Esta relación es crítica para las autorizaciones: al aprobar una prestación
// se consulta qué plan tiene activo el afiliado para calcular coseguros.

namespace SSI.API.Services
{
    // Servicio de lógica de negocio para la relación Afiliado-Plan.
    // Implementa IAfiliadoPlanService (interfaz que usa el controlador).
    // Patrón Repository: toda persistencia se delega al _repository.
    // Patrón Result: los métodos de escritura retornan (Data, Error) en lugar de lanzar excepciones.
    public class AfiliadoPlanService
        : IAfiliadoPlanService
    {
        // Repositorio inyectado vía DI. Maneja los accesos a la base de datos
        // para la entidad AfiliadoPlan y sus entidades relacionadas (Afiliado, Plan).
        private readonly IAfiliadoPlanRepository
            _repository;

        // Constructor para inyección de dependencias.
        // ASP.NET Core resuelve IAfiliadoPlanRepository automáticamente.
        public AfiliadoPlanService(
            IAfiliadoPlanRepository repository)
        {
            _repository = repository;
        }

        // Lista paginada de relaciones Afiliado-Plan.
        // Permite filtrar por texto (busca en nombre de afiliado, código de plan, etc.)
        // y opcionalmente mostrar registros inactivos (EsActivo=false).
        // Retorna un PagedResponseDto con los ítems de la página y metadatos de navegación.
        public async Task<
            PagedResponseDto<AfiliadoPlanDto>>
            ObtenerPaginadoAsync(
                int pagina,
                int tamanioPagina,
                string? buscar,
                bool incluirInactivos)
        {
            // Página mínima: 1. Valores negativos o cero se corrigen.
            pagina = pagina < 1
                ? 1
                : pagina;

            // Tamaño entre 10 (por defecto) y 100 (máximo por llamada).
            // Evita peticiones abusivas que traigan toda la tabla de una vez.
            tamanioPagina = tamanioPagina switch
            {
                < 1 => 10,
                > 100 => 100,
                _ => tamanioPagina
            };

            var resultado =
                await _repository
                    .ObtenerPaginadoAsync(
                        pagina,
                        tamanioPagina,
                        buscar,
                        incluirInactivos);

            // División entera con redondeo hacia arriba para calcular cuántas páginas existen.
            var totalPaginas =
                resultado.TotalRegistros == 0
                    ? 0
                    : (int)Math.Ceiling(
                        resultado.TotalRegistros /
                        (double)tamanioPagina);

            // Proyección de entidades de dominio a DTOs usando LINQ Select.
            // El DTO incluye datos denormalizados: nombre del afiliado y nombre del plan,
            // que vienen de las navegaciones EF Core (Afiliado y Plan cargados por Include).
            return new PagedResponseDto<
                AfiliadoPlanDto>
            {
                Items = resultado.Items
                    .Select(MapearDto)
                    .ToList(),

                PaginaActual = pagina,
                TamanioPagina = tamanioPagina,
                TotalRegistros =
                    resultado.TotalRegistros,
                TotalPaginas = totalPaginas
            };
        }

        // Obtiene una relación Afiliado-Plan por su clave primaria (IdAfiliadoPlan).
        // Retorna null si no existe; el controlador convierte null en HTTP 404.
        public async Task<AfiliadoPlanDto?>
            ObtenerPorIdAsync(int id)
        {
            var afiliadoPlan =
                await _repository
                    .ObtenerPorIdAsync(id);

            return afiliadoPlan is null
                ? null
                : MapearDto(afiliadoPlan);
        }

        // Crea una nueva relación Afiliado-Plan (vincula un afiliado a un plan de cobertura).
        // Flujo de validaciones antes de persistir:
        //   1. Que el Afiliado exista y esté activo.
        //   2. Que el Plan exista y esté activo.
        //   3. Que no exista ya esa combinación (duplicado).
        //   4. Que las fechas sean coherentes (FechaBaja no anterior a FechaAlta).
        // Retorna: (AfiliadoPlanDto creado, null) en éxito,
        //          (null, mensaje de error) en cualquier fallo.
        public async Task<(
            AfiliadoPlanDto? AfiliadoPlan,
            string? Error)>
            CrearAsync(
                AfiliadoPlanCreateDto dto)
        {
            // ValidarRelacionAsync comprueba la existencia y estado activo
            // tanto del Afiliado como del Plan antes de continuar.
            var validacionRelacion =
                await ValidarRelacionAsync(
                    dto.IdAfiliado,
                    dto.IdPlan);

            if (validacionRelacion is not null)
            {
                return (
                    null,
                    validacionRelacion);
            }

            // Protección contra duplicados: un afiliado no puede estar vinculado
            // dos veces al mismo plan. Si ya existe la combinación, se rechaza.
            if (await _repository
                .ExisteRelacionAsync(
                    dto.IdAfiliado,
                    dto.IdPlan))
            {
                return (
                    null,
                    "El afiliado ya se encuentra relacionado con ese plan.");
            }

            // Si no se proporcionó FechaAlta, se usa la fecha de hoy.
            // .Date elimina la parte horaria para guardar solo la fecha.
            var fechaAlta =
                dto.FechaAlta?.Date ??
                DateTime.Today;

            // ValidarFechas: FechaBaja no puede ser anterior a FechaAlta.
            var validacionFechas =
                ValidarFechas(
                    fechaAlta,
                    dto.FechaBaja);

            if (validacionFechas is not null)
            {
                return (
                    null,
                    validacionFechas);
            }

            // Construcción de la entidad de dominio con los datos validados.
            var afiliadoPlan =
                new AfiliadoPlan
                {
                    IdAfiliado =
                        dto.IdAfiliado,

                    IdPlan =
                        dto.IdPlan,

                    FechaAlta =
                        fechaAlta,

                    FechaBaja =
                        dto.FechaBaja?.Date,

                    EsActivo =
                        dto.EsActivo
                };

            // Consistencia entre EsActivo y FechaBaja:
            // Si está activo, FechaBaja debe ser null (no tiene fecha de fin).
            // Si está inactivo y no se dio FechaBaja, se usa hoy como fecha de baja.
            if (afiliadoPlan.EsActivo)
            {
                afiliadoPlan.FechaBaja = null;
            }
            else
            {
                afiliadoPlan.FechaBaja ??=
                    DateTime.Today;
            }

            await _repository
                .CrearAsync(afiliadoPlan);

            // Se vuelve a consultar la BD para obtener la entidad con las navegaciones
            // (Afiliado y Plan) cargadas, necesarias para construir el DTO completo.
            var afiliadoPlanCreado =
                await _repository
                    .ObtenerPorIdAsync(
                        afiliadoPlan
                            .IdAfiliadoPlan);

            return (
                afiliadoPlanCreado is null
                    ? null
                    : MapearDto(
                        afiliadoPlanCreado),
                null);
        }

        // Actualiza una relación Afiliado-Plan existente.
        // Permite cambiar el afiliado, el plan, las fechas o el estado activo.
        // Aplica las mismas validaciones que CrearAsync, pero excluye el propio
        // registro al verificar duplicados (para no rechazar un update sin cambios).
        public async Task<(
            AfiliadoPlanDto? AfiliadoPlan,
            string? Error)>
            ActualizarAsync(
                int id,
                AfiliadoPlanUpdateDto dto)
        {
            // Primero se carga el registro actual para verificar que existe.
            var afiliadoPlan =
                await _repository
                    .ObtenerPorIdAsync(id);

            if (afiliadoPlan is null)
            {
                return (
                    null,
                    "No se encontró la relación entre el afiliado y el plan.");
            }

            // Validar que el nuevo Afiliado y Plan propuestos existan y estén activos.
            var validacionRelacion =
                await ValidarRelacionAsync(
                    dto.IdAfiliado,
                    dto.IdPlan);

            if (validacionRelacion is not null)
            {
                return (
                    null,
                    validacionRelacion);
            }

            // Al verificar duplicados, se pasa "id" para excluir el registro actual.
            // Así, si no se cambió la combinación Afiliado-Plan, no falla por duplicado.
            if (await _repository
                .ExisteRelacionAsync(
                    dto.IdAfiliado,
                    dto.IdPlan,
                    id))
            {
                return (
                    null,
                    "Ya existe otra relación entre ese afiliado y ese plan.");
            }

            // Validación de coherencia entre las fechas del DTO entrante.
            var validacionFechas =
                ValidarFechas(
                    dto.FechaAlta,
                    dto.FechaBaja);

            if (validacionFechas is not null)
            {
                return (
                    null,
                    validacionFechas);
            }

            // Se sobreescriben los campos de la entidad cargada en memoria.
            // EF Core rastrea los cambios y genera el UPDATE solo con los campos modificados.
            afiliadoPlan.IdAfiliado =
                dto.IdAfiliado;

            afiliadoPlan.IdPlan =
                dto.IdPlan;

            afiliadoPlan.FechaAlta =
                dto.FechaAlta.Date;

            afiliadoPlan.FechaBaja =
                dto.FechaBaja?.Date;

            afiliadoPlan.EsActivo =
                dto.EsActivo;

            // Misma lógica de consistencia que en CrearAsync.
            if (afiliadoPlan.EsActivo)
            {
                afiliadoPlan.FechaBaja = null;
            }
            else
            {
                afiliadoPlan.FechaBaja ??=
                    DateTime.Today;
            }

            await _repository
                .ActualizarAsync(afiliadoPlan);

            // Se recarga desde la BD para devolver el DTO con datos actualizados
            // incluyendo las navegaciones (nombre del afiliado, nombre del plan).
            var afiliadoPlanActualizado =
                await _repository
                    .ObtenerPorIdAsync(id);

            return (
                afiliadoPlanActualizado is null
                    ? null
                    : MapearDto(
                        afiliadoPlanActualizado),
                null);
        }

        // Baja lógica: marca EsActivo=false y registra FechaBaja.
        // No elimina la fila de la base de datos (soft delete).
        // Esto preserva el historial de cobertura del afiliado.
        public async Task<
            (bool Exito, string? Error)>
            EliminarAsync(int id)
        {
            var afiliadoPlan =
                await _repository
                    .ObtenerPorIdAsync(id);

            if (afiliadoPlan is null)
            {
                return (
                    false,
                    "No se encontró la relación entre el afiliado y el plan.");
            }

            // Guardia: dar de baja algo ya inactivo es un error de lógica.
            if (!afiliadoPlan.EsActivo)
            {
                return (
                    false,
                    "La relación entre el afiliado y el plan ya se encuentra inactiva.");
            }

            // BajaLogicaAsync pone EsActivo=false y FechaBaja=hoy. No hace DELETE.
            await _repository
                .BajaLogicaAsync(afiliadoPlan);

            return (true, null);
        }

        // Método auxiliar reutilizado en CrearAsync y ActualizarAsync.
        // Valida que el Afiliado y el Plan referenciados existan en la BD
        // y que ambos estén activos (EsActivo=true).
        // Retorna null si todo está bien, o un mensaje de error si algo falla.
        private async Task<string?>
            ValidarRelacionAsync(
                int idAfiliado,
                int idPlan)
        {
            // Verificación de existencia del afiliado (puede haberse borrado).
            if (!await _repository
                .ExisteAfiliadoAsync(idAfiliado))
            {
                return
                    "No se encontró el afiliado seleccionado.";
            }

            // Verificación de que el afiliado no esté dado de baja.
            // No tiene sentido vincular un plan a un afiliado inactivo.
            if (!await _repository
                .AfiliadoActivoAsync(idAfiliado))
            {
                return
                    "El afiliado seleccionado se encuentra inactivo.";
            }

            // Verificación de existencia del plan de cobertura.
            if (!await _repository
                .ExistePlanAsync(idPlan))
            {
                return
                    "No se encontró el plan seleccionado.";
            }

            // Verificación de que el plan esté vigente (EsActivo=true).
            if (!await _repository
                .PlanActivoAsync(idPlan))
            {
                return
                    "El plan seleccionado se encuentra inactivo.";
            }

            // null significa "sin errores": se puede continuar con la operación.
            return null;
        }

        // Valida que las fechas sean cronológicamente coherentes.
        // Regla: FechaBaja (fin de vigencia) no puede ser anterior a FechaAlta (inicio).
        // FechaBaja es opcional (null = plan aún vigente), en ese caso no se valida.
        private static string? ValidarFechas(
            DateTime fechaAlta,
            DateTime? fechaBaja)
        {
            if (fechaBaja.HasValue &&
                fechaBaja.Value.Date <
                fechaAlta.Date)
            {
                return
                    "La fecha de baja no puede ser anterior a la fecha de alta.";
            }

            return null;
        }

        // Proyecta la entidad AfiliadoPlan (modelo de dominio) al DTO de respuesta.
        // Accede a las propiedades de navegación: afiliadoPlan.Afiliado y afiliadoPlan.Plan,
        // que EF Core carga mediante Include() en el repositorio.
        // El DTO desnormaliza el nombre completo del afiliado ("Apellido, Nombre")
        // y los datos del plan (Codigo, Nombre) para que el frontend no necesite
        // hacer llamadas adicionales.
        private static AfiliadoPlanDto MapearDto(
            AfiliadoPlan afiliadoPlan)
        {
            return new AfiliadoPlanDto
            {
                IdAfiliadoPlan =
                    afiliadoPlan.IdAfiliadoPlan,

                IdAfiliado =
                    afiliadoPlan.IdAfiliado,

                // NumeroAfiliado: identificador legible del afiliado (ej: "00123456").
                NumeroAfiliado =
                    afiliadoPlan
                        .Afiliado
                        .NumeroAfiliado,

                // Formato "Apellido, Nombre" para mostrar en tablas y reportes.
                NombreCompletoAfiliado =
                    $"{afiliadoPlan.Afiliado.Apellido}, " +
                    $"{afiliadoPlan.Afiliado.Nombre}",

                IdPlan =
                    afiliadoPlan.IdPlan,

                CodigoPlan =
                    afiliadoPlan.Plan.Codigo,

                NombrePlan =
                    afiliadoPlan.Plan.Nombre,

                // FechaAlta: desde cuándo el afiliado pertenece a este plan.
                FechaAlta =
                    afiliadoPlan.FechaAlta,

                // FechaBaja: hasta cuándo (null si sigue activo).
                FechaBaja =
                    afiliadoPlan.FechaBaja,

                EsActivo =
                    afiliadoPlan.EsActivo
            };
        }
    }
}
