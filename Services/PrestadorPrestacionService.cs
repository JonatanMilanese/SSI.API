using SSI.API.DTOs.Common;
using SSI.API.DTOs.PrestadoresPrestaciones;
using SSI.API.Interfaces;
using SSI.API.Models;

// PrestadorPrestacion: tabla de unión N:N entre Prestador y Prestacion.
//
// ¿Por qué N:N? Un médico (Prestador) puede realizar múltiples tipos de
// prestaciones (consultas, cirugías, estudios, etc.). Y una prestación
// puede ser realizada por múltiples prestadores. Por eso no hay una FK
// directa; existe esta tabla intermedia que registra cada combinación válida.
//
// VALIDACIÓN CRÍTICA en autorizaciones:
// Al crear una autorización, el sistema verifica que el Prestador elegido
// tenga ACTIVA la relación con la Prestación solicitada. Si no existe la fila
// (o está inactiva), la autorización no puede generarse.
// Esto garantiza que solo médicos habilitados para cada procedimiento puedan
// realizar prestaciones cubiertas por la obra social.
//
// Ejemplo:
//   Dr. García → Consulta Cardiología (activo) ✓
//   Dr. García → Cirugía Cardíaca (activo) ✓
//   Dr. García → Laboratorio de análisis (inactivo) ✗ → no puede hacer eso
//   Dra. López → Laboratorio de análisis (activo) ✓

namespace SSI.API.Services
{
    // Servicio de lógica de negocio para la relación Prestador-Prestación.
    // Implementa IPrestadorPrestacionService (interfaz del controlador).
    // Patrón Repository: sin acceso directo a la BD.
    // Patrón Result: tuplas (Data, Error) en lugar de excepciones.
    public class PrestadorPrestacionService
        : IPrestadorPrestacionService
    {
        // Repositorio inyectado por DI. Gestiona la tabla PrestadorPrestacion
        // e incluye las navegaciones a Prestador y Prestacion con Include().
        private readonly
            IPrestadorPrestacionRepository
            _repository;

        // Constructor: ASP.NET Core resuelve la dependencia automáticamente.
        public PrestadorPrestacionService(
            IPrestadorPrestacionRepository
                repository)
        {
            _repository = repository;
        }

        // Lista paginada de vínculos Prestador-Prestación.
        // Permite buscar por texto (nombre del prestador, código de prestación, etc.)
        // y filtrar por estado activo/inactivo.
        // Retorna PagedResponseDto con ítems y metadatos de paginación.
        public async Task<
            PagedResponseDto<
                PrestadorPrestacionDto>>
            ObtenerPaginadoAsync(
                int pagina,
                int tamanioPagina,
                string? buscar,
                bool incluirInactivos)
        {
            // Límites de paginación: mínimo 1, máximo 100 registros por página.
            pagina = pagina < 1
                ? 1
                : pagina;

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

            // Redondeo hacia arriba: si hay 15 registros y 10 por página → 2 páginas.
            var totalPaginas =
                resultado.TotalRegistros == 0
                    ? 0
                    : (int)Math.Ceiling(
                        resultado.TotalRegistros /
                        (double)tamanioPagina);

            // Se proyectan las entidades a DTOs usando el helper MapearDto.
            return new PagedResponseDto<
                PrestadorPrestacionDto>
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

        // Obtiene un vínculo Prestador-Prestación por su clave primaria.
        // Retorna null si no existe (el controlador responde HTTP 404).
        public async Task<
            PrestadorPrestacionDto?>
            ObtenerPorIdAsync(int id)
        {
            var relacion =
                await _repository
                    .ObtenerPorIdAsync(id);

            return relacion is null
                ? null
                : MapearDto(relacion);
        }

        // Registra que un Prestador puede realizar una Prestación determinada.
        // Esta es la operación de "habilitación": le da permiso al prestador
        // para que sus autorizaciones incluyan esa prestación.
        //
        // Validaciones en orden:
        //   1. Prestador existe y está activo.
        //   2. Prestación existe y está activa.
        //   3. La combinación no existe ya (sin duplicados).
        //
        // Retorna Result Pattern: (DTO, null) en éxito, (null, "mensaje") en error.
        public async Task<(
            PrestadorPrestacionDto?
                PrestadorPrestacion,
            string? Error)>
            CrearAsync(
                PrestadorPrestacionCreateDto dto)
        {
            // ValidarRelacionAsync verifica existencia y estado activo de ambos lados.
            var validacionRelacion =
                await ValidarRelacionAsync(
                    dto.IdPrestador,
                    dto.IdPrestacion);

            if (validacionRelacion is not null)
            {
                return (
                    null,
                    validacionRelacion);
            }

            // Prevención de duplicados: la misma combinación Prestador+Prestación
            // no puede existir dos veces en la tabla.
            if (await _repository
                .ExisteRelacionAsync(
                    dto.IdPrestador,
                    dto.IdPrestacion))
            {
                return (
                    null,
                    "El prestador ya se encuentra relacionado con esa prestación.");
            }

            // Se construye la entidad de la tabla N:N.
            var relacion =
                new PrestadorPrestacion
                {
                    IdPrestador =
                        dto.IdPrestador,

                    IdPrestacion =
                        dto.IdPrestacion,

                    EsActivo =
                        dto.EsActivo
                };

            // El repositorio hace el INSERT. Después del await, la entidad
            // tiene el IdPrestadorPrestacion generado por la base de datos.
            await _repository.CrearAsync(relacion);

            // Se reconsulta con las propiedades de navegación (Prestador y Prestacion)
            // para poder construir el DTO completo con nombres y códigos.
            var relacionCreada =
                await _repository
                    .ObtenerPorIdAsync(
                        relacion
                            .IdPrestadorPrestacion);

            return (
                relacionCreada is null
                    ? null
                    : MapearDto(relacionCreada),
                null);
        }

        // Modifica un vínculo Prestador-Prestación existente.
        // Caso de uso típico: cambiar el estado activo (habilitar/deshabilitar)
        // o corregir una asociación incorrecta.
        // Al verificar duplicados se excluye el registro actual (parámetro id).
        public async Task<(
            PrestadorPrestacionDto?
                PrestadorPrestacion,
            string? Error)>
            ActualizarAsync(
                int id,
                PrestadorPrestacionUpdateDto dto)
        {
            // Se carga el registro a modificar. Si no existe, error inmediato.
            var relacion =
                await _repository
                    .ObtenerPorIdAsync(id);

            if (relacion is null)
            {
                return (
                    null,
                    "No se encontró la relación entre el prestador y la prestación.");
            }

            // Validar nuevamente la existencia y estado de las entidades referenciadas.
            var validacionRelacion =
                await ValidarRelacionAsync(
                    dto.IdPrestador,
                    dto.IdPrestacion);

            if (validacionRelacion is not null)
            {
                return (
                    null,
                    validacionRelacion);
            }

            // El tercer parámetro "id" excluye el propio registro en la búsqueda de duplicados.
            // Así, si no se cambia la combinación, no falla con "ya existe".
            if (await _repository
                .ExisteRelacionAsync(
                    dto.IdPrestador,
                    dto.IdPrestacion,
                    id))
            {
                return (
                    null,
                    "Ya existe otra relación entre ese prestador y esa prestación.");
            }

            // Se actualizan los campos de la entidad ya rastreada por EF Core.
            relacion.IdPrestador =
                dto.IdPrestador;

            relacion.IdPrestacion =
                dto.IdPrestacion;

            relacion.EsActivo =
                dto.EsActivo;

            // EF Core genera UPDATE solo con los campos modificados (change tracking).
            await _repository
                .ActualizarAsync(relacion);

            // Recarga desde BD para obtener las navegaciones actualizadas.
            var relacionActualizada =
                await _repository
                    .ObtenerPorIdAsync(id);

            return (
                relacionActualizada is null
                    ? null
                    : MapearDto(
                        relacionActualizada),
                null);
        }

        // Baja lógica del vínculo Prestador-Prestación (soft delete).
        // Escenario: el Dr. García ya no puede realizar "Consulta Cardiología"
        // (perdió la certificación). Se marca inactivo; no se borra la fila.
        //
        // IMPACTO CRÍTICO: a partir de este momento, si se intenta crear una
        // autorización para ese prestador con esa prestación, el sistema la rechazará.
        // Las autorizaciones históricas ya creadas no se ven afectadas.
        public async Task<
            (bool Exito, string? Error)>
            EliminarAsync(int id)
        {
            var relacion =
                await _repository
                    .ObtenerPorIdAsync(id);

            if (relacion is null)
            {
                return (
                    false,
                    "No se encontró la relación entre el prestador y la prestación.");
            }

            // Guardia: si ya está inactivo, no hay nada que hacer.
            if (!relacion.EsActivo)
            {
                return (
                    false,
                    "La relación entre el prestador y la prestación ya se encuentra inactiva.");
            }

            // BajaLogicaAsync pone EsActivo=false. No ejecuta DELETE SQL.
            await _repository
                .BajaLogicaAsync(relacion);

            return (true, null);
        }

        // Método auxiliar reutilizable para validar las entidades de la relación.
        // Comprueba que el Prestador y la Prestación existan Y estén activos.
        // Se usa tanto en CrearAsync como en ActualizarAsync para no duplicar lógica.
        // Retorna null si todo es válido, o el primer mensaje de error encontrado.
        private async Task<string?>
            ValidarRelacionAsync(
                int idPrestador,
                int idPrestacion)
        {
            // ¿El prestador está registrado en el sistema?
            if (!await _repository
                .ExistePrestadorAsync(idPrestador))
            {
                return
                    "No se encontró el prestador seleccionado.";
            }

            // ¿El prestador está habilitado? Un prestador dado de baja no puede
            // tener nuevas asociaciones con prestaciones.
            if (!await _repository
                .PrestadorActivoAsync(idPrestador))
            {
                return
                    "El prestador seleccionado se encuentra inactivo.";
            }

            // ¿La prestación existe en el catálogo de prestaciones?
            if (!await _repository
                .ExistePrestacionAsync(
                    idPrestacion))
            {
                return
                    "No se encontró la prestación seleccionada.";
            }

            // ¿La prestación está vigente en el catálogo? Una prestación inactiva
            // no puede asignarse a nuevos prestadores.
            if (!await _repository
                .PrestacionActivaAsync(
                    idPrestacion))
            {
                return
                    "La prestación seleccionada se encuentra inactiva.";
            }

            // Todas las validaciones pasaron: se puede continuar.
            return null;
        }

        // Proyección de la entidad de dominio PrestadorPrestacion al DTO de respuesta.
        // Accede a las navegaciones que EF Core carga con Include():
        //   relacion.Prestador  → Codigo y Nombre del profesional
        //   relacion.Prestacion → Codigo y Descripcion del tipo de prestación
        // El DTO es el objeto que el controlador serializa a JSON en la respuesta HTTP.
        private static PrestadorPrestacionDto
            MapearDto(
                PrestadorPrestacion relacion)
        {
            return new PrestadorPrestacionDto
            {
                // Id único de la fila en la tabla N:N.
                IdPrestadorPrestacion =
                    relacion
                        .IdPrestadorPrestacion,

                IdPrestador =
                    relacion.IdPrestador,

                // Datos del Prestador via navegación EF Core.
                CodigoPrestador =
                    relacion.Prestador.Codigo,

                NombrePrestador =
                    relacion.Prestador.Nombre,

                IdPrestacion =
                    relacion.IdPrestacion,

                // Datos de la Prestación via navegación EF Core.
                CodigoPrestacion =
                    relacion.Prestacion.Codigo,

                // La Prestación tiene "Descripcion" (no "Nombre") por convención del dominio.
                DescripcionPrestacion =
                    relacion.Prestacion.Descripcion,

                // Estado de ESTA RELACIÓN (no del prestador ni de la prestación en sí).
                EsActivo =
                    relacion.EsActivo
            };
        }
    }
}
