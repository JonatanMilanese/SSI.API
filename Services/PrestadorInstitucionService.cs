using SSI.API.DTOs.Common;
using SSI.API.DTOs.PrestadoresInstituciones;
using SSI.API.Interfaces;
using SSI.API.Models;

// PrestadorInstitucion: tabla de unión que implementa la relación N:N
// entre Prestador e Institucion (clínicas, hospitales, centros de salud).
//
// ¿Por qué N:N? Un mismo médico (Prestador) puede atender en varias clínicas
// (Instituciones), y una clínica puede tener varios médicos. Esta tabla registra
// exactamente en qué lugares trabaja cada prestador.
//
// Ejemplo real:
//   Dr. García → Clínica del Sol (activo)
//   Dr. García → Hospital Central (activo)
//   Dr. García → Sanatorio Norte (inactivo → se fue de ahí)
//
// El campo EsActivo permite la baja lógica: cuando un prestador deja de trabajar
// en una institución, se marca como inactivo en lugar de borrar la fila.
// Esto preserva el historial para auditorías y evita inconsistencias en
// autorizaciones históricas que referenciaban esa combinación.

namespace SSI.API.Services
{
    // Servicio de lógica de negocio para la relación Prestador-Institución.
    // Implementa IPrestadorInstitucionService (interfaz que usa el controlador).
    // Sigue el patrón Repository y el patrón Result.
    public class PrestadorInstitucionService
        : IPrestadorInstitucionService
    {
        // Repositorio inyectado por DI. Accede a la tabla PrestadorInstitucion
        // y a las entidades relacionadas (Prestador, Institucion) via Include.
        private readonly
            IPrestadorInstitucionRepository
            _repository;

        // Constructor para inyección de dependencias.
        public PrestadorInstitucionService(
            IPrestadorInstitucionRepository
                repository)
        {
            _repository = repository;
        }

        // Lista paginada de vínculos Prestador-Institución.
        // El texto de búsqueda puede filtrar por nombre de prestador,
        // nombre de institución, códigos, etc. (según implementación del repositorio).
        // incluirInactivos=false muestra solo vínculos vigentes.
        public async Task<
            PagedResponseDto<
                PrestadorInstitucionDto>>
            ObtenerPaginadoAsync(
                int pagina,
                int tamanioPagina,
                string? buscar,
                bool incluirInactivos)
        {
            // Corrección de parámetros de paginación fuera de rango.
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

            // Math.Ceiling para que 11 registros / 10 por página = 2 páginas (no 1).
            var totalPaginas =
                resultado.TotalRegistros == 0
                    ? 0
                    : (int)Math.Ceiling(
                        resultado.TotalRegistros /
                        (double)tamanioPagina);

            // Proyección de entidades a DTOs con Select(MapearDto).
            return new PagedResponseDto<
                PrestadorInstitucionDto>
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

        // Obtiene un vínculo específico Prestador-Institución por su Id.
        // Retorna null si no existe (el controlador responde HTTP 404).
        public async Task<
            PrestadorInstitucionDto?>
            ObtenerPorIdAsync(int id)
        {
            var relacion =
                await _repository
                    .ObtenerPorIdAsync(id);

            return relacion is null
                ? null
                : MapearDto(relacion);
        }

        // Registra que un Prestador trabaja en una Institución.
        // Validaciones previas a la inserción:
        //   1. Que el Prestador exista y esté activo.
        //   2. Que la Institución exista y esté activa.
        //   3. Que la combinación (Prestador, Institución) no exista ya.
        // Usa Result Pattern: retorna (DTO, null) en éxito o (null, error) en fallo.
        public async Task<(
            PrestadorInstitucionDto?
                PrestadorInstitucion,
            string? Error)>
            CrearAsync(
                PrestadorInstitucionCreateDto dto)
        {
            // Valida existencia y estado activo de ambas entidades referenciadas.
            var validacionRelacion =
                await ValidarRelacionAsync(
                    dto.IdPrestador,
                    dto.IdInstitucion);

            if (validacionRelacion is not null)
            {
                return (
                    null,
                    validacionRelacion);
            }

            // Prevención de duplicados: la misma combinación Prestador+Institución
            // no puede aparecer dos veces activa al mismo tiempo.
            if (await _repository
                .ExisteRelacionAsync(
                    dto.IdPrestador,
                    dto.IdInstitucion))
            {
                return (
                    null,
                    "El prestador ya se encuentra relacionado con esa institución.");
                // Nota: si existe pero está inactiva, el repositorio puede o no
                // considerarla como duplicado según su implementación.
            }

            // Se construye la entidad de la tabla de unión N:N.
            var relacion =
                new PrestadorInstitucion
                {
                    IdPrestador =
                        dto.IdPrestador,

                    IdInstitucion =
                        dto.IdInstitucion,

                    EsActivo =
                        dto.EsActivo
                };

            // El repositorio hace el INSERT en la tabla PrestadorInstitucion.
            // Después del await, relacion.IdPrestadorInstitucion tiene el valor generado por la BD.
            await _repository.CrearAsync(relacion);

            // Se reconsulta para obtener las propiedades de navegación (Prestador, Institucion)
            // que son necesarias para construir el DTO con nombres y códigos.
            var relacionCreada =
                await _repository
                    .ObtenerPorIdAsync(
                        relacion
                            .IdPrestadorInstitucion);

            return (
                relacionCreada is null
                    ? null
                    : MapearDto(relacionCreada),
                null);
        }

        // Modifica un vínculo Prestador-Institución existente.
        // Permite cambiar el prestador, la institución o el estado activo.
        // Al verificar duplicados se excluye el propio registro (parámetro id),
        // para que un update sin cambios no falle por "ya existe".
        public async Task<(
            PrestadorInstitucionDto?
                PrestadorInstitucion,
            string? Error)>
            ActualizarAsync(
                int id,
                PrestadorInstitucionUpdateDto dto)
        {
            // Se carga el registro existente; si no está, retorna error.
            var relacion =
                await _repository
                    .ObtenerPorIdAsync(id);

            if (relacion is null)
            {
                return (
                    null,
                    "No se encontró la relación entre el prestador y la institución.");
            }

            // Validar que el nuevo Prestador y la nueva Institución sean válidos.
            var validacionRelacion =
                await ValidarRelacionAsync(
                    dto.IdPrestador,
                    dto.IdInstitucion);

            if (validacionRelacion is not null)
            {
                return (
                    null,
                    validacionRelacion);
            }

            // Verificar duplicados excluyendo el registro que se está actualizando (id).
            if (await _repository
                .ExisteRelacionAsync(
                    dto.IdPrestador,
                    dto.IdInstitucion,
                    id))
            {
                return (
                    null,
                    "Ya existe otra relación entre ese prestador y esa institución.");
            }

            // Aplicar los cambios en la entidad cargada en memoria.
            // EF Core detecta los cambios (change tracking) y generará el UPDATE.
            relacion.IdPrestador =
                dto.IdPrestador;

            relacion.IdInstitucion =
                dto.IdInstitucion;

            relacion.EsActivo =
                dto.EsActivo;

            await _repository
                .ActualizarAsync(relacion);

            // Se recarga para obtener las navegaciones actualizadas.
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

        // Baja lógica del vínculo Prestador-Institución.
        // Escenario: el Dr. García dejó de atender en la Clínica del Sol.
        // Se marca EsActivo=false; la fila permanece en la BD para el historial.
        // NO hace DELETE físico (soft delete).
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
                    "No se encontró la relación entre el prestador y la institución.");
            }

            // Guardia: no se puede dar de baja algo que ya está inactivo.
            if (!relacion.EsActivo)
            {
                return (
                    false,
                    "La relación entre el prestador y la institución ya se encuentra inactiva.");
            }

            // BajaLogicaAsync setea EsActivo=false y persiste el cambio.
            await _repository
                .BajaLogicaAsync(relacion);

            return (true, null);
        }

        // Validaciones compartidas entre CrearAsync y ActualizarAsync.
        // Verifica que tanto el Prestador como la Institución existan en la BD
        // y que ambos tengan EsActivo=true.
        // Retorna null si todo es válido, o un string con el mensaje de error.
        private async Task<string?>
            ValidarRelacionAsync(
                int idPrestador,
                int idInstitucion)
        {
            // ¿El prestador existe en la tabla Prestadores?
            if (!await _repository
                .ExistePrestadorAsync(idPrestador))
            {
                return
                    "No se encontró el prestador seleccionado.";
            }

            // ¿El prestador está activo? No se puede vincular a uno dado de baja.
            if (!await _repository
                .PrestadorActivoAsync(idPrestador))
            {
                return
                    "El prestador seleccionado se encuentra inactivo.";
            }

            // ¿La institución existe en la tabla Instituciones?
            if (!await _repository
                .ExisteInstitucionAsync(
                    idInstitucion))
            {
                return
                    "No se encontró la institución seleccionada.";
            }

            // ¿La institución está activa? No se puede vincular a una cerrada.
            if (!await _repository
                .InstitucionActivaAsync(
                    idInstitucion))
            {
                return
                    "La institución seleccionada se encuentra inactiva.";
            }

            // Todo correcto: se puede proceder con la operación.
            return null;
        }

        // Convierte la entidad de dominio PrestadorInstitucion al DTO de respuesta.
        // Accede a las propiedades de navegación cargadas con Include por el repositorio:
        //   relacion.Prestador → Codigo y Nombre del prestador
        //   relacion.Institucion → Codigo y Nombre de la institución
        // El DTO es lo que el controlador serializa a JSON y envía al cliente.
        private static PrestadorInstitucionDto
            MapearDto(
                PrestadorInstitucion relacion)
        {
            return new PrestadorInstitucionDto
            {
                // Clave primaria de la tabla de unión N:N.
                IdPrestadorInstitucion =
                    relacion
                        .IdPrestadorInstitucion,

                IdPrestador =
                    relacion.IdPrestador,

                // Datos del Prestador (via propiedad de navegación EF Core).
                CodigoPrestador =
                    relacion.Prestador.Codigo,

                NombrePrestador =
                    relacion.Prestador.Nombre,

                IdInstitucion =
                    relacion.IdInstitucion,

                // Datos de la Institución (via propiedad de navegación EF Core).
                CodigoInstitucion =
                    relacion.Institucion.Codigo,

                NombreInstitucion =
                    relacion.Institucion.Nombre,

                // Estado de la relación (no del prestador ni de la institución).
                EsActivo =
                    relacion.EsActivo
            };
        }
    }
}
