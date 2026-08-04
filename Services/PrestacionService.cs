// ============================================================
// PrestacionService.cs
// Servicio de lógica de negocio para la entidad Prestacion.
//
// Una Prestación es un SERVICIO MÉDICO que la obra social puede
// autorizar a sus afiliados. Ejemplos: consulta médica, análisis
// de sangre, radiografía, internación, cirugía, etc.
//
// Propiedades clave de una Prestación:
//   - Codigo:          identificador alfanumérico único (ej: "CON001", "RX-TORAX")
//   - Descripcion:     nombre legible del servicio
//   - Tipo:            categoría (ej: "Consulta", "Laboratorio", "Diagnóstico")
//   - TopeAnual:       cantidad máxima de veces que un afiliado puede usar
//                      esta prestación en un año calendario. Null = sin límite.
//   - ImporteBase:     valor monetario unitario de la prestación (en pesos).
//                      Se usa junto con PorcentajeCoseguroAfiliado del Plan
//                      para calcular cuánto paga el afiliado.
//   - EsPorPresupuesto: si true, la autorización SIEMPRE requiere revisión
//                      de un Auditor antes de aprobarse (prestaciones costosas
//                      o especiales que necesitan control adicional).
//
// Este servicio implementa IPrestacionService y solo llama al repositorio.
// NUNCA accede a la base de datos directamente.
// ============================================================

using SSI.API.DTOs.Common;
using SSI.API.DTOs.Prestaciones;
using SSI.API.Interfaces;
using SSI.API.Models;

namespace SSI.API.Services
{
    // Implementa IPrestacionService (contrato definido en Interfaces/).
    // Registrado en Program.cs con AddScoped para inyección de dependencias.
    public class PrestacionService : IPrestacionService
    {
        // Repositorio de prestaciones inyectado por constructor.
        // Usar la interfaz IPrestacionRepository (no la clase concreta)
        // desacopla el servicio de la implementación real de acceso a datos,
        // permitiendo tests unitarios con mocks y cambios de ORM sin tocar el servicio.
        private readonly IPrestacionRepository _repository;

        // Constructor: ASP.NET Core inyecta automáticamente la implementación
        // concreta de IPrestacionRepository registrada en Program.cs.
        public PrestacionService(
            IPrestacionRepository repository)
        {
            _repository = repository;
        }

        // ------------------------------------------------------------
        // ObtenerPaginadoAsync
        // ------------------------------------------------------------
        // Devuelve una página de prestaciones con soporte de búsqueda
        // y filtrado por estado activo/inactivo.
        //
        // Parámetros:
        //   pagina           - número de página solicitada (1-based)
        //   tamanioPagina    - cantidad de registros por página (1 a 100)
        //   buscar           - texto para filtrar por código/descripción (nullable)
        //   incluirInactivas - si true, incluye prestaciones con EsActivo=false
        //
        // Retorna: PagedResponseDto<PrestacionDto> — colección paginada de DTOs
        public async Task<PagedResponseDto<PrestacionDto>>
            ObtenerPaginadoAsync(
                int pagina,
                int tamanioPagina,
                string? buscar,
                bool incluirInactivas)
        {
            // Normalización de la página: si llega un valor inválido (<1), se usa 1.
            pagina = pagina < 1 ? 1 : pagina;

            // Switch expression para limitar el tamaño de página:
            // Mínimo 10 (default si viene <1), máximo 100 (protección contra
            // consultas que traigan toda la tabla de golpe).
            tamanioPagina = tamanioPagina switch
            {
                < 1 => 10,
                > 100 => 100,
                _ => tamanioPagina
            };

            // Delega la consulta al repositorio. Este método en el repositorio
            // aplica los filtros, el paginado (OFFSET/FETCH o Skip/Take en EF)
            // y devuelve tanto los items de la página como el total de registros.
            var resultado =
                await _repository.ObtenerPaginadoAsync(
                    pagina,
                    tamanioPagina,
                    buscar,
                    incluirInactivas);

            // Cálculo del total de páginas: Math.Ceiling redondea hacia arriba.
            // Ejemplo: 25 registros / 10 por página = 2.5 -> 3 páginas.
            // Si no hay registros, totalPaginas es 0 (evita división por cero).
            var totalPaginas = resultado.TotalRegistros == 0
                ? 0
                : (int)Math.Ceiling(
                    resultado.TotalRegistros /
                    (double)tamanioPagina);

            // Construye el DTO de respuesta paginada.
            // Los items se convierten de Prestacion (entidad) a PrestacionDto
            // usando LINQ Select + el método MapearDto.
            return new PagedResponseDto<PrestacionDto>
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
        // Busca una prestación por su ID primario (IdPrestacion).
        //
        // Retorna:
        //   PrestacionDto  - si se encontró (mapeada a DTO)
        //   null           - si no existe prestación con ese ID
        //                    (el controlador devuelve 404 Not Found)
        public async Task<PrestacionDto?> ObtenerPorIdAsync(
            int id)
        {
            var prestacion =
                await _repository.ObtenerPorIdAsync(id);

            // Si el repositorio devuelve null, no existe -> retorna null.
            // Si existe, se mapea a DTO antes de retornar.
            return prestacion is null
                ? null
                : MapearDto(prestacion);
        }

        // ------------------------------------------------------------
        // CrearAsync — RESULT PATTERN
        // ------------------------------------------------------------
        // Crea una nueva prestación en el catálogo de la obra social.
        //
        // RESULT PATTERN: este método NO lanza excepciones para errores
        // de negocio. En cambio, retorna una tupla:
        //   - Prestacion: el DTO de la prestación creada (null si hubo error)
        //   - Error:      mensaje descriptivo del error (null si tuvo éxito)
        //
        // Ventajas del Result Pattern:
        //   - El controlador maneja errores sin try/catch.
        //   - Los errores de negocio son flujo normal, no excepciones.
        //   - Más eficiente (no hay stack unwinding de excepciones).
        //
        // Recibe: PrestacionCreateDto — DTO específico para la operación de creación.
        //   Solo contiene los campos que el cliente debe proveer al crear.
        public async Task<(PrestacionDto? Prestacion, string? Error)>
            CrearAsync(PrestacionCreateDto dto)
        {
            // Sanitización: se eliminan espacios del código antes de validar.
            var codigo = dto.Codigo.Trim();

            // VALIDACIÓN: El código de prestación debe ser único en el sistema.
            // El código es el identificador de negocio (ej: "MED001"), diferente
            // al IdPrestacion que es la PK técnica (autoincremental en la BD).
            // Si ya existe otro con el mismo código, se rechaza la creación.
            if (await _repository.ExisteCodigoAsync(codigo))
            {
                return (
                    null,
                    "Ya existe una prestación con ese código.");
            }

            // CONSTRUCCIÓN DE LA ENTIDAD: se crea el objeto de dominio Prestacion
            // con los valores del DTO. Se aplica Trim() para limpiar espacios.
            var prestacion = new Prestacion
            {
                Codigo = codigo,
                Descripcion = dto.Descripcion.Trim(),
                Tipo = dto.Tipo.Trim(),
                // TopeAnual es nullable: null significa sin límite anual.
                // Si tiene valor, define la cantidad máxima de autorizaciones
                // por año que puede tener un afiliado de esta prestación.
                TopeAnual = dto.TopeAnual,
                // ImporteBase: valor monetario base de la prestación.
                // Lo que paga el afiliado = ImporteBase * PorcentajeCoseguroAfiliado del Plan.
                ImporteBase = dto.ImporteBase,
                // EsPorPresupuesto: si true, cualquier autorización de esta prestación
                // va automáticamente a revisión de Auditor, independientemente de otros criterios.
                EsPorPresupuesto = dto.EsPorPresupuesto,
                EsActivo = dto.EsActivo
            };

            // Persiste la nueva prestación en la BD a través del repositorio.
            await _repository.CrearAsync(prestacion);

            // Éxito: retorna el DTO de la prestación creada, con Error = null.
            return (MapearDto(prestacion), null);
        }

        // ------------------------------------------------------------
        // ActualizarAsync — RESULT PATTERN
        // ------------------------------------------------------------
        // Modifica los datos de una prestación existente en el catálogo.
        //
        // Errores posibles:
        //   - Prestación no encontrada (id inexistente)
        //   - Código duplicado con otra prestación diferente
        //
        // Recibe: id de la prestación a modificar + PrestacionUpdateDto
        //   (DTO de actualización; puede tener campos diferentes al CreateDto)
        public async Task<(PrestacionDto? Prestacion, string? Error)>
            ActualizarAsync(
                int id,
                PrestacionUpdateDto dto)
        {
            // PASO 1: Verificar que existe la prestación a actualizar.
            // Se carga la entidad rastreada por EF Core (tracked entity)
            // para que al llamar a ActualizarAsync, EF detecte los cambios.
            var prestacion =
                await _repository.ObtenerPorIdAsync(id);

            if (prestacion is null)
            {
                return (
                    null,
                    "No se encontró la prestación.");
            }

            var codigo = dto.Codigo.Trim();

            // VALIDACIÓN: Unicidad del código excluyendo el registro actual.
            // El segundo parámetro 'id' evita que el sistema detecte como
            // "duplicado" el propio código de la prestación que se está editando.
            // Ejemplo: si "MED001" ya existe y es la prestación con id=5 que
            // estamos editando, no debe considerarse duplicado de sí misma.
            if (await _repository.ExisteCodigoAsync(
                codigo,
                id))
            {
                return (
                    null,
                    "Ya existe otra prestación con ese código.");
            }

            // ACTUALIZACIÓN DE CAMPOS: sobreescribe los valores de la entidad
            // con los del DTO. EF Core rastrea estos cambios automáticamente.
            prestacion.Codigo = codigo;
            prestacion.Descripcion =
                dto.Descripcion.Trim();
            prestacion.Tipo = dto.Tipo.Trim();
            prestacion.TopeAnual = dto.TopeAnual;
            prestacion.ImporteBase = dto.ImporteBase;
            prestacion.EsPorPresupuesto =
                dto.EsPorPresupuesto;
            prestacion.EsActivo = dto.EsActivo;

            // Persiste los cambios. El repositorio ejecuta el UPDATE en la BD.
            await _repository.ActualizarAsync(prestacion);

            return (MapearDto(prestacion), null);
        }

        // ------------------------------------------------------------
        // EliminarAsync — BAJA LÓGICA (Soft Delete)
        // ------------------------------------------------------------
        // Desactiva una prestación del catálogo. NO hace DELETE físico.
        //
        // POR QUÉ SOFT DELETE EN PRESTACIONES:
        // Una prestación puede tener autorizaciones históricas asociadas.
        // Borrarla físicamente rompería esas referencias y el historial
        // de autorizaciones quedaría incompleto. En cambio, marcar
        // EsActivo=false hace que no aparezca en listados activos pero
        // se preserve el registro y su historial.
        //
        // Retorna (bool Exito, string? Error):
        //   (true, null)     -> baja lógica exitosa
        //   (false, mensaje) -> error: no encontrada o ya inactiva
        public async Task<(bool Exito, string? Error)>
            EliminarAsync(int id)
        {
            var prestacion =
                await _repository.ObtenerPorIdAsync(id);

            // Si no existe la prestación, se informa el error.
            if (prestacion is null)
            {
                return (
                    false,
                    "No se encontró la prestación.");
            }

            // VALIDACIÓN IDEMPOTENCIA: no tiene sentido dar de baja algo
            // que ya está inactivo. Se devuelve error para informar al usuario.
            if (!prestacion.EsActivo)
            {
                return (
                    false,
                    "La prestación ya se encuentra inactiva.");
            }

            // BajaLogicaAsync implementa el soft delete:
            // setea EsActivo=false (y posiblemente una FechaBaja)
            // y persiste el cambio en la BD sin hacer DELETE.
            await _repository.BajaLogicaAsync(prestacion);

            return (true, null);
        }

        // ------------------------------------------------------------
        // MapearDto (método privado de mapeo)
        // ------------------------------------------------------------
        // Convierte la entidad de dominio Prestacion (Model/EF Core)
        // en un PrestacionDto (DTO de salida) para la respuesta de la API.
        //
        // RAZÓN DEL MAPEO:
        // La entidad Prestacion puede tener propiedades de navegación
        // de EF Core (ej: colecciones de PrestadorPrestacion) que no
        // deben exponerse. El DTO garantiza que solo se envíen los campos
        // que el cliente necesita y que el contrato de la API sea estable
        // aunque la entidad interna cambie.
        //
        // Es private static: no usa estado de la instancia y no necesita
        // el campo _repository.
        private static PrestacionDto MapearDto(
            Prestacion prestacion)
        {
            return new PrestacionDto
            {
                IdPrestacion = prestacion.IdPrestacion,
                Codigo = prestacion.Codigo,
                Descripcion = prestacion.Descripcion,
                Tipo = prestacion.Tipo,
                // TopeAnual se expone tal cual: null indica sin límite.
                TopeAnual = prestacion.TopeAnual,
                // ImporteBase expuesto para que el frontend pueda mostrar
                // el costo estimado de la prestación al afiliado.
                ImporteBase = prestacion.ImporteBase,
                // EsPorPresupuesto: el frontend usa este flag para indicar
                // al usuario que su autorización requerirá revisión de auditor.
                EsPorPresupuesto =
                    prestacion.EsPorPresupuesto,
                EsActivo = prestacion.EsActivo
            };
        }
    }
}
