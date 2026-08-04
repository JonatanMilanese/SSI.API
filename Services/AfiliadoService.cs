// ============================================================
// AfiliadoService.cs
// Servicio de lógica de negocio para la entidad Afiliado.
//
// Un Afiliado es el PACIENTE de la obra social: la persona que
// tiene cobertura médica y puede solicitar autorizaciones de
// prestaciones. Cada afiliado se identifica con un número de
// afiliado único (distinto del nro de documento) y puede estar
// vinculado a uno o más Planes vigentes (tabla AfiliadoPlan).
//
// Este servicio implementa la interfaz IAfiliadoService y es
// la ÚNICA capa que contiene reglas de negocio relacionadas
// con afiliados. Los controladores llaman a este servicio;
// este servicio llama al repositorio. NUNCA accede a la DB
// directamente — eso es responsabilidad del repositorio.
// ============================================================

using SSI.API.DTOs.Afiliados;
using SSI.API.DTOs.Common;
using SSI.API.Interfaces;
using SSI.API.Models;

namespace SSI.API.Services
{
    // La clase implementa IAfiliadoService, que define el contrato
    // (los métodos públicos que el controlador puede llamar).
    // Registrada en Program.cs con AddScoped para que el contenedor
    // de DI la inyecte automáticamente donde se necesite.
    public class AfiliadoService : IAfiliadoService
    {
        // Dependencia al repositorio de afiliados.
        // Se inyecta por constructor (Dependency Injection).
        // Usar la INTERFAZ (no la clase concreta) permite cambiar
        // la implementación real sin modificar este servicio,
        // y facilita los tests unitarios con mocks.
        private readonly IAfiliadoRepository _repository;

        // Constructor: el contenedor de DI de ASP.NET Core
        // resuelve e inyecta automáticamente la implementación
        // registrada para IAfiliadoRepository.
        public AfiliadoService(
            IAfiliadoRepository repository)
        {
            _repository = repository;
        }

        // ------------------------------------------------------------
        // ObtenerPaginadoAsync
        // ------------------------------------------------------------
        // Devuelve una página de afiliados, con soporte de búsqueda
        // y filtrado por estado activo/inactivo.
        //
        // Parámetros:
        //   pagina          - número de página solicitada (1-based)
        //   tamanioPagina   - registros por página (entre 1 y 100)
        //   buscar          - texto libre para filtrar (nullable)
        //   incluirInactivos- si true, también devuelve afiliados con EsActivo=false
        //
        // Retorna: PagedResponseDto<AfiliadoDto> con items mapeados a DTO
        // y metadatos de paginación (página actual, total de páginas, etc.)
        public async Task<PagedResponseDto<AfiliadoDto>>
            ObtenerPaginadoAsync(
                int pagina,
                int tamanioPagina,
                string? buscar,
                bool incluirInactivos)
        {
            // Sanitización de parámetros de paginación:
            // Si llega un número de página menor a 1 (inválido), se fuerza a 1.
            pagina = pagina < 1 ? 1 : pagina;

            // Switch expression de C# para normalizar el tamaño de página:
            // - Menor a 1: se usa el default de 10
            // - Mayor a 100: se limita a 100 (evita consultas masivas a la BD)
            // - Cualquier otro valor: se usa tal cual
            tamanioPagina = tamanioPagina switch
            {
                < 1 => 10,
                > 100 => 100,
                _ => tamanioPagina
            };

            // Delega la consulta paginada al repositorio.
            // El repositorio se encarga de la query SQL / EF Core.
            // Devuelve un objeto con Items (lista) y TotalRegistros (count).
            var resultado =
                await _repository.ObtenerPaginadoAsync(
                    pagina,
                    tamanioPagina,
                    buscar,
                    incluirInactivos);

            // Calcula cuántas páginas hay en total.
            // Math.Ceiling redondea hacia arriba para incluir la última
            // página aunque esté incompleta.
            // Si no hay registros, totalPaginas = 0 (evita división por cero).
            var totalPaginas = resultado.TotalRegistros == 0
                ? 0
                : (int)Math.Ceiling(
                    resultado.TotalRegistros /
                    (double)tamanioPagina);

            // Construye y retorna el DTO de respuesta paginada.
            // IMPORTANTE: los Items se mapean de entidad (Afiliado, Model)
            // a DTO (AfiliadoDto) usando MapearDto. Nunca se expone
            // la entidad del dominio directamente a la API.
            return new PagedResponseDto<AfiliadoDto>
            {
                Items = resultado.Items
                    .Select(MapearDto)   // proyecta cada Afiliado -> AfiliadoDto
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
        // Busca un afiliado por su ID primario (IdAfiliado).
        //
        // Retorna:
        //   AfiliadoDto  - si se encontró el afiliado
        //   null         - si no existe un afiliado con ese ID
        //
        // El controlador usa este null para devolver 404 Not Found.
        public async Task<AfiliadoDto?> ObtenerPorIdAsync(
            int id)
        {
            var afiliado =
                await _repository.ObtenerPorIdAsync(id);

            // Operador ternario con pattern matching:
            // Si el repositorio devuelve null (no existe), retorna null.
            // Si existe, lo convierte a DTO antes de devolverlo.
            return afiliado is null
                ? null
                : MapearDto(afiliado);
        }

        // ------------------------------------------------------------
        // CrearAsync — RESULT PATTERN
        // ------------------------------------------------------------
        // Crea un nuevo afiliado en el sistema.
        //
        // Usa el RESULT PATTERN: en lugar de lanzar excepciones para
        // errores de negocio, retorna una tupla con dos campos:
        //   - Afiliado: el DTO del afiliado creado (null si hubo error)
        //   - Error:    mensaje de error legible (null si tuvo éxito)
        //
        // El controlador evalúa si Error != null para devolver 400 BadRequest,
        // o si Afiliado != null para devolver 201 Created.
        //
        // Recibe: AfiliadoCreateDto — DTO de entrada para creación
        //   (distinto de AfiliadoUpdateDto y AfiliadoDto de salida)
        public async Task<
            (AfiliadoDto? Afiliado, string? Error)>
            CrearAsync(AfiliadoCreateDto dto)
        {
            // VALIDACIÓN 1: Fecha de nacimiento no puede ser futura.
            // Delega la validación a un método privado reutilizable.
            // Si retorna un string, hay error -> se devuelve la tupla de error.
            var validacionFecha =
                ValidarFechaNacimiento(dto.FechaNacimiento);

            if (validacionFecha is not null)
            {
                return (null, validacionFecha);
            }

            // Sanitización: se elimina espacios al inicio/fin del número de afiliado.
            // Se hace ANTES de la validación de unicidad para comparar limpio.
            var numeroAfiliado =
                dto.NumeroAfiliado.Trim();

            // VALIDACIÓN 2: El número de afiliado debe ser único en el sistema.
            // La obra social asigna un número único a cada afiliado (ej: "123456-01").
            // Si ya existe otro con ese número, se rechaza la creación.
            if (await _repository.ExisteNumeroAfiliadoAsync(
                numeroAfiliado))
            {
                return (
                    null,
                    "Ya existe un afiliado con ese número.");
            }

            // CREACIÓN DE LA ENTIDAD: se construye el objeto de dominio Afiliado
            // a partir del DTO de entrada. Se aplica Trim() a todos los strings
            // para evitar guardar espacios en blanco innecesarios.
            var afiliado = new Afiliado
            {
                NumeroAfiliado = numeroAfiliado,
                TipoDocumento =
                    dto.TipoDocumento.Trim(),
                NroDocumento =
                    dto.NroDocumento.Trim(),
                Apellido = dto.Apellido.Trim(),
                Nombre = dto.Nombre.Trim(),
                FechaNacimiento =
                    dto.FechaNacimiento,
                Sexo = dto.Sexo.Trim(),
                // Localidad es opcional (nullable). LimpiarTextoOpcional
                // devuelve null si está vacío o solo espacios.
                Localidad =
                    LimpiarTextoOpcional(dto.Localidad),
                // Si no se indica FechaAlta, se usa el día de hoy.
                FechaAlta =
                    dto.FechaAlta ?? DateTime.Today,
                FechaBaja = null,
                EsActivo = dto.EsActivo
            };

            // LÓGICA DE BAJA LÓGICA EN CREACIÓN:
            // Aunque es infrecuente, se puede crear un afiliado ya inactivo
            // (ej: importaciones históricas). En ese caso, se registra la
            // FechaBaja como hoy si no viene en el DTO.
            if (!afiliado.EsActivo)
            {
                afiliado.FechaBaja = DateTime.Today;
            }

            // Persiste el nuevo afiliado en la base de datos a través del repositorio.
            // El repositorio maneja el INSERT y actualiza el Id generado por la BD.
            await _repository.CrearAsync(afiliado);

            // Éxito: retorna el DTO del afiliado creado, con Error = null.
            return (MapearDto(afiliado), null);
        }

        // ------------------------------------------------------------
        // ActualizarAsync — RESULT PATTERN
        // ------------------------------------------------------------
        // Actualiza los datos de un afiliado existente.
        //
        // Retorna tupla (AfiliadoDto?, string?) — mismo Result Pattern que Crear.
        // Errores posibles: no encontrado, fecha inválida, número duplicado.
        //
        // Recibe: id del afiliado a modificar + AfiliadoUpdateDto (DTO de entrada
        // para actualizaciones; puede diferir de CreateDto, ej. lleva FechaBaja).
        public async Task<
            (AfiliadoDto? Afiliado, string? Error)>
            ActualizarAsync(
                int id,
                AfiliadoUpdateDto dto)
        {
            // PASO 1: Buscar el afiliado en la BD.
            // Si no existe, no hay nada que actualizar -> error 404 conceptual.
            var afiliado =
                await _repository.ObtenerPorIdAsync(id);

            if (afiliado is null)
            {
                return (
                    null,
                    "No se encontró el afiliado.");
            }

            // VALIDACIÓN 1: Fecha de nacimiento no puede ser futura.
            var validacionFecha =
                ValidarFechaNacimiento(dto.FechaNacimiento);

            if (validacionFecha is not null)
            {
                return (null, validacionFecha);
            }

            // VALIDACIÓN 2: Coherencia temporal de fechas de vigencia.
            // Si se informa FechaBaja, esta no puede ser anterior a la FechaAlta,
            // ya que lógicamente el afiliado no puede darse de baja antes de darse de alta.
            if (dto.FechaBaja.HasValue &&
                dto.FechaBaja.Value.Date <
                dto.FechaAlta.Date)
            {
                return (
                    null,
                    "La fecha de baja no puede ser anterior a la fecha de alta.");
            }

            var numeroAfiliado =
                dto.NumeroAfiliado.Trim();

            // VALIDACIÓN 3: Unicidad del número de afiliado (excluyendo el propio registro).
            // El segundo parámetro 'id' le indica al repositorio que ignore el afiliado
            // actual al buscar duplicados — de lo contrario, un afiliado no podría
            // guardarse con su mismo número (lo detectaría como duplicado de sí mismo).
            if (await _repository.ExisteNumeroAfiliadoAsync(
                numeroAfiliado,
                id))
            {
                return (
                    null,
                    "Ya existe otro afiliado con ese número.");
            }

            // ACTUALIZACIÓN DE CAMPOS: se sobreescriben los valores de la entidad
            // recuperada de la BD con los valores del DTO recibido del cliente.
            afiliado.NumeroAfiliado =
                numeroAfiliado;
            afiliado.TipoDocumento =
                dto.TipoDocumento.Trim();
            afiliado.NroDocumento =
                dto.NroDocumento.Trim();
            afiliado.Apellido =
                dto.Apellido.Trim();
            afiliado.Nombre =
                dto.Nombre.Trim();
            afiliado.FechaNacimiento =
                dto.FechaNacimiento;
            afiliado.Sexo =
                dto.Sexo.Trim();
            afiliado.Localidad =
                LimpiarTextoOpcional(dto.Localidad);
            afiliado.FechaAlta =
                dto.FechaAlta;
            afiliado.FechaBaja =
                dto.FechaBaja;
            afiliado.EsActivo =
                dto.EsActivo;

            // LÓGICA DE CONSISTENCIA EsActivo / FechaBaja:
            // Si el afiliado se reactiva (EsActivo = true), se limpia la FechaBaja
            // (no puede estar activo y tener fecha de baja al mismo tiempo).
            // Si pasa a inactivo y no tiene FechaBaja, se asigna hoy como fecha de baja.
            // El operador ??= asigna solo si el lado izquierdo es null.
            if (afiliado.EsActivo)
            {
                afiliado.FechaBaja = null;
            }
            else
            {
                afiliado.FechaBaja ??= DateTime.Today;
            }

            // Persiste los cambios en la BD. EF Core detecta los cambios
            // en la entidad rastreada y genera el UPDATE correspondiente.
            await _repository.ActualizarAsync(afiliado);

            return (MapearDto(afiliado), null);
        }

        // ------------------------------------------------------------
        // EliminarAsync — BAJA LÓGICA (Soft Delete)
        // ------------------------------------------------------------
        // "Elimina" un afiliado del sistema de forma LÓGICA, no física.
        //
        // CONCEPTO CLAVE — SOFT DELETE:
        // En este sistema NUNCA se ejecuta un DELETE físico sobre la tabla
        // de afiliados. En cambio, se marca el registro como inactivo
        // (EsActivo = false) y se registra la FechaBaja.
        // Esto permite:
        //   - Mantener el historial de autorizaciones vinculadas al afiliado.
        //   - Auditar quién estuvo activo en qué momento.
        //   - Reactivar un afiliado si fue dado de baja por error.
        //
        // Retorna (bool Exito, string? Error):
        //   (true, null)     -> baja lógica realizada exitosamente
        //   (false, mensaje) -> error: no encontrado o ya inactivo
        public async Task<(bool Exito, string? Error)>
            EliminarAsync(int id)
        {
            var afiliado =
                await _repository.ObtenerPorIdAsync(id);

            // Si no existe en la BD, no se puede dar de baja.
            if (afiliado is null)
            {
                return (
                    false,
                    "No se encontró el afiliado.");
            }

            // VALIDACIÓN IDEMPOTENCIA: si ya está inactivo, no tiene sentido
            // volver a darlo de baja. Se informa el error en lugar de operar.
            if (!afiliado.EsActivo)
            {
                return (
                    false,
                    "El afiliado ya se encuentra inactivo.");
            }

            // BajaLogicaAsync es el método del repositorio que implementa
            // el soft delete: setea EsActivo=false y FechaBaja=hoy, y persiste.
            await _repository.BajaLogicaAsync(afiliado);

            return (true, null);
        }

        // ------------------------------------------------------------
        // ValidarFechaNacimiento (método privado de validación)
        // ------------------------------------------------------------
        // Valida que la fecha de nacimiento, si viene informada, no sea futura.
        // Una persona no puede haber nacido en el futuro.
        //
        // Retorna:
        //   null   -> la fecha es válida (o es null, lo que se acepta)
        //   string -> mensaje de error si la fecha es futura
        //
        // Es private static porque no necesita acceder a estado de la instancia.
        // Se reutiliza tanto en Crear como en Actualizar.
        private static string? ValidarFechaNacimiento(
            DateTime? fechaNacimiento)
        {
            if (fechaNacimiento.HasValue &&
                fechaNacimiento.Value.Date > DateTime.Today)
            {
                return "La fecha de nacimiento no puede ser futura.";
            }

            return null;
        }

        // ------------------------------------------------------------
        // LimpiarTextoOpcional (método privado utilitario)
        // ------------------------------------------------------------
        // Normaliza campos de texto opcionales (nullable):
        //   - Si el texto es null, vacío o solo espacios -> devuelve null
        //   - Si tiene contenido -> devuelve el texto con Trim()
        //
        // Se usa para campos como Localidad que son opcionales en el modelo.
        // Garantiza que la BD no guarde strings vacíos ("   ") en lugar de null.
        private static string? LimpiarTextoOpcional(
            string? texto)
        {
            return string.IsNullOrWhiteSpace(texto)
                ? null
                : texto.Trim();
        }

        // ------------------------------------------------------------
        // MapearDto (método privado de mapeo)
        // ------------------------------------------------------------
        // Convierte una entidad de dominio (Afiliado — clase del Model)
        // en un DTO de salida (AfiliadoDto) para enviarlo a la API.
        //
        // POR QUÉ SE HACE ESTE MAPEO:
        // - Las entidades del dominio están acopladas a la BD (EF Core).
        //   Exponer la entidad directamente puede filtrar datos internos.
        // - El DTO controla exactamente qué campos ve el cliente.
        // - El DTO puede tener forma diferente a la entidad (renombrado,
        //   campos calculados, campos omitidos, etc.).
        //
        // Es private static porque no modifica estado de la instancia.
        // Se llama desde ObtenerPorIdAsync, ObtenerPaginadoAsync,
        // CrearAsync y ActualizarAsync.
        private static AfiliadoDto MapearDto(
            Afiliado afiliado)
        {
            return new AfiliadoDto
            {
                IdAfiliado =
                    afiliado.IdAfiliado,
                NumeroAfiliado =
                    afiliado.NumeroAfiliado,
                TipoDocumento =
                    afiliado.TipoDocumento,
                NroDocumento =
                    afiliado.NroDocumento,
                Apellido =
                    afiliado.Apellido,
                Nombre =
                    afiliado.Nombre,
                FechaNacimiento =
                    afiliado.FechaNacimiento,
                Sexo =
                    afiliado.Sexo,
                Localidad =
                    afiliado.Localidad,
                FechaAlta =
                    afiliado.FechaAlta,
                FechaBaja =
                    afiliado.FechaBaja,
                EsActivo =
                    afiliado.EsActivo
            };
        }
    }
}
