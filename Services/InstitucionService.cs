// ============================================================
// InstitucionService.cs
// Servicio de lógica de negocio para la entidad Institucion.
//
// Una Institución es el ESTABLECIMIENTO DE SALUD donde se brinda
// la prestación médica al afiliado. Puede ser una clínica, hospital,
// sanatorio, laboratorio de análisis, centro de diagnóstico, etc.
//
// Propiedades clave de una Institución:
//   - Codigo:          identificador alfanumérico único (ej: "CLI001", "LAB-CENTRAL")
//   - Nombre:          nombre del establecimiento (ej: "Clínica del Sol")
//   - TipoInstitucion: tipo de establecimiento (ej: "Clínica", "Laboratorio",
//                      "Centro de Diagnóstico", "Sanatorio") — campo opcional
//   - Localidad:       ciudad o localidad donde está ubicada — campo opcional
//   - Domicilio:       dirección física del establecimiento — campo opcional
//   - Telefono:        teléfono de contacto — campo opcional
//   - Email:           correo electrónico de contacto — campo opcional
//
// Relación con otras entidades:
//   - PrestadorInstitucion: tabla intermedia que vincula a los Prestadores
//     (médicos/profesionales) que trabajan en esta institución.
//     Un prestador puede trabajar en múltiples instituciones y una
//     institución puede tener múltiples prestadores.
//
// Este servicio implementa IInstitucionService y solo llama al repositorio.
// NUNCA accede a la base de datos directamente.
// ============================================================

using SSI.API.DTOs.Common;
using SSI.API.DTOs.Instituciones;
using SSI.API.Interfaces;
using SSI.API.Models;

namespace SSI.API.Services
{
    // Implementa IInstitucionService (contrato definido en Interfaces/).
    // Registrado en Program.cs con AddScoped para inyección de dependencias.
    public class InstitucionService : IInstitucionService
    {
        // Repositorio de instituciones inyectado por constructor.
        // Programar contra la interfaz IInstitucionRepository
        // (no contra la clase concreta) desacopla el servicio
        // de la implementación real de EF Core, permitiendo
        // tests unitarios con mocks y flexibilidad para cambios futuros.
        private readonly IInstitucionRepository _repository;

        // Constructor: ASP.NET Core inyecta automáticamente
        // la implementación concreta de IInstitucionRepository
        // registrada en el contenedor de DI de Program.cs.
        public InstitucionService(
            IInstitucionRepository repository)
        {
            _repository = repository;
        }

        // ------------------------------------------------------------
        // ObtenerPaginadoAsync
        // ------------------------------------------------------------
        // Devuelve una página de instituciones con soporte de búsqueda
        // y filtrado por estado activo/inactivo.
        //
        // Parámetros:
        //   pagina           - número de página solicitada (1-based)
        //   tamanioPagina    - registros por página (mínimo 1, máximo 100)
        //   buscar           - texto libre para filtrar por nombre/código (nullable)
        //   incluirInactivas - si true, incluye instituciones con EsActivo=false
        //
        // Retorna: PagedResponseDto<InstitucionDto> con items mapeados a DTO
        // y metadatos de paginación para que el frontend construya la paginación.
        public async Task<PagedResponseDto<InstitucionDto>>
            ObtenerPaginadoAsync(
                int pagina,
                int tamanioPagina,
                string? buscar,
                bool incluirInactivas)
        {
            // Normalización de la página: valores menores a 1 se corrigen a 1.
            pagina = pagina < 1 ? 1 : pagina;

            // Switch expression para limitar el tamaño de página:
            // - Menos de 1 -> default 10 registros
            // - Más de 100 -> máximo 100 registros (protege contra consultas masivas)
            // - Cualquier otro valor -> se usa tal cual
            tamanioPagina = tamanioPagina switch
            {
                < 1 => 10,
                > 100 => 100,
                _ => tamanioPagina
            };

            // Delega la consulta paginada al repositorio.
            // El repositorio aplica los filtros, el paginado (Skip/Take en EF Core)
            // y devuelve los items de la página junto con el total de registros.
            var resultado =
                await _repository.ObtenerPaginadoAsync(
                    pagina,
                    tamanioPagina,
                    buscar,
                    incluirInactivas);

            // Cálculo del total de páginas usando Math.Ceiling (redondeo hacia arriba).
            // Ejemplo: 23 registros / 10 por página = 2.3 -> 3 páginas.
            // Si no hay registros (0), totalPaginas = 0 para evitar división por cero.
            var totalPaginas = resultado.TotalRegistros == 0
                ? 0
                : (int)Math.Ceiling(
                    resultado.TotalRegistros /
                    (double)tamanioPagina);

            // Construye y retorna el DTO de respuesta paginada.
            // Los items se proyectan de entidad Institucion a InstitucionDto
            // usando LINQ Select + MapearDto. Nunca se expone la entidad directamente.
            return new PagedResponseDto<InstitucionDto>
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
        // Busca una institución por su ID primario (IdInstitucion).
        //
        // Retorna:
        //   InstitucionDto  - si se encontró (mapeada a DTO)
        //   null            - si no existe institución con ese ID
        //                     (el controlador devuelve 404 Not Found al cliente)
        public async Task<InstitucionDto?> ObtenerPorIdAsync(
            int id)
        {
            var institucion =
                await _repository.ObtenerPorIdAsync(id);

            // Pattern matching: si el repositorio devuelve null, retorna null.
            // Si existe la institución, la convierte a DTO antes de retornar.
            return institucion is null
                ? null
                : MapearDto(institucion);
        }

        // ------------------------------------------------------------
        // CrearAsync — RESULT PATTERN
        // ------------------------------------------------------------
        // Registra una nueva institución en el sistema.
        //
        // RESULT PATTERN: retorna una tupla en lugar de lanzar excepciones
        // para los errores de validación de negocio:
        //   - Institucion: DTO de la institución creada (null si hubo error)
        //   - Error:       mensaje de error (null si el proceso fue exitoso)
        //
        // El controlador evalúa la tupla:
        //   - Si Error != null -> devuelve 400 Bad Request con el mensaje
        //   - Si Institucion != null -> devuelve 201 Created con el DTO
        //
        // Recibe: InstitucionCreateDto — DTO de entrada específico para creación.
        //   Solo contiene los campos que el cliente debe proveer al registrar
        //   una nueva institución.
        public async Task<
            (InstitucionDto? Institucion, string? Error)>
            CrearAsync(InstitucionCreateDto dto)
        {
            // Sanitización del código antes de la validación de unicidad.
            var codigo = dto.Codigo.Trim();

            // VALIDACIÓN: El código de la institución debe ser único en el sistema.
            // El código es el identificador de negocio (ej: "CLI001"),
            // distinto del IdInstitucion que es la PK técnica autoincremental.
            // Si ya existe otra institución con ese código, se rechaza la creación.
            if (await _repository.ExisteCodigoAsync(codigo))
            {
                return (
                    null,
                    "Ya existe una institución con ese código.");
            }

            // CONSTRUCCIÓN DE LA ENTIDAD: se arma el objeto de dominio Institucion
            // con los valores del DTO de entrada.
            //
            // CAMPOS OPCIONALES: TipoInstitucion, Localidad, Domicilio, Telefono
            // y Email son opcionales (string?). Se usa LimpiarTextoOpcional para:
            //   - Devolver null si vienen vacíos o con solo espacios
            //   - Aplicar Trim() si tienen contenido real
            // Esto garantiza que la BD almacene null en lugar de strings vacíos.
            var institucion = new Institucion
            {
                Codigo = codigo,
                Nombre = dto.Nombre.Trim(),
                // TipoInstitucion es opcional: puede no venir del cliente.
                // Ejemplos de valores: "Clínica", "Sanatorio", "Laboratorio", "Hospital"
                TipoInstitucion =
                    LimpiarTextoOpcional(dto.TipoInstitucion),
                Localidad =
                    LimpiarTextoOpcional(dto.Localidad),
                Domicilio =
                    LimpiarTextoOpcional(dto.Domicilio),
                Telefono =
                    LimpiarTextoOpcional(dto.Telefono),
                Email =
                    LimpiarTextoOpcional(dto.Email),
                EsActivo = dto.EsActivo
            };

            // Persiste la nueva institución en la BD a través del repositorio.
            // El repositorio ejecuta el INSERT y actualiza el IdInstitucion generado.
            await _repository.CrearAsync(institucion);

            // Éxito: retorna el DTO mapeado con Error = null.
            return (MapearDto(institucion), null);
        }

        // ------------------------------------------------------------
        // ActualizarAsync — RESULT PATTERN
        // ------------------------------------------------------------
        // Modifica los datos de una institución existente.
        //
        // Errores posibles:
        //   - Institución no encontrada (id inexistente en la BD)
        //   - Código duplicado con otra institución diferente
        //
        // Recibe: id de la institución a modificar + InstitucionUpdateDto
        //   (DTO de actualización; puede tener los mismos campos que CreateDto
        //   ya que Institución no tiene campos de fechas de vigencia propias).
        public async Task<
            (InstitucionDto? Institucion, string? Error)>
            ActualizarAsync(
                int id,
                InstitucionUpdateDto dto)
        {
            // PASO 1: Verificar que la institución existe antes de modificarla.
            // Se carga la entidad rastreada por EF Core (tracked entity) para
            // que los cambios de campos sean detectados automáticamente al persistir.
            var institucion =
                await _repository.ObtenerPorIdAsync(id);

            if (institucion is null)
            {
                return (
                    null,
                    "No se encontró la institución.");
            }

            var codigo = dto.Codigo.Trim();

            // VALIDACIÓN: Unicidad del código excluyendo el propio registro.
            // El parámetro 'id' le indica al repositorio que ignore esta
            // institución al verificar duplicados. Sin esto, si se actualiza
            // la institución con el mismo código que ya tenía, el sistema
            // reportaría incorrectamente que está duplicado.
            if (await _repository.ExisteCodigoAsync(
                codigo,
                id))
            {
                return (
                    null,
                    "Ya existe otra institución con ese código.");
            }

            // ACTUALIZACIÓN DE CAMPOS: se sobreescriben las propiedades de la
            // entidad rastreada por EF Core con los valores del DTO.
            // Los campos opcionales pasan por LimpiarTextoOpcional.
            institucion.Codigo = codigo;
            institucion.Nombre = dto.Nombre.Trim();
            institucion.TipoInstitucion =
                LimpiarTextoOpcional(dto.TipoInstitucion);
            institucion.Localidad =
                LimpiarTextoOpcional(dto.Localidad);
            institucion.Domicilio =
                LimpiarTextoOpcional(dto.Domicilio);
            institucion.Telefono =
                LimpiarTextoOpcional(dto.Telefono);
            institucion.Email =
                LimpiarTextoOpcional(dto.Email);
            institucion.EsActivo = dto.EsActivo;

            // Persiste los cambios mediante el repositorio (ejecuta UPDATE en la BD).
            await _repository.ActualizarAsync(institucion);

            return (MapearDto(institucion), null);
        }

        // ------------------------------------------------------------
        // EliminarAsync — BAJA LÓGICA (Soft Delete)
        // ------------------------------------------------------------
        // Desactiva una institución del sistema. NO realiza DELETE físico.
        //
        // POR QUÉ SOFT DELETE EN INSTITUCIONES:
        // Una institución puede estar referenciada en:
        //   - PrestadorInstitucion: prestadores que trabajan ahí
        //   - Autorizaciones: autorizaciones emitidas para ser atendidas en ese lugar
        // Un DELETE físico rompería estas relaciones y el historial de atenciones.
        // Con soft delete (EsActivo=false) la institución deja de aparecer en
        // listados activos pero sus datos históricos permanecen intactos.
        //
        // Retorna (bool Exito, string? Error):
        //   (true, null)     -> baja lógica realizada exitosamente
        //   (false, mensaje) -> error: no encontrada o ya inactiva
        public async Task<(bool Exito, string? Error)>
            EliminarAsync(int id)
        {
            var institucion =
                await _repository.ObtenerPorIdAsync(id);

            // Si no existe, no se puede dar de baja.
            if (institucion is null)
            {
                return (
                    false,
                    "No se encontró la institución.");
            }

            // VALIDACIÓN DE IDEMPOTENCIA: si ya está inactiva, se informa el error.
            // Esto evita confusión: si el cliente llama dos veces al endpoint de
            // eliminar, la segunda vez recibe un error claro en lugar de silencio.
            if (!institucion.EsActivo)
            {
                return (
                    false,
                    "La institución ya se encuentra inactiva.");
            }

            // BajaLogicaAsync implementa el soft delete en el repositorio:
            // setea EsActivo=false y persiste el cambio.
            // La institución sigue en la BD pero no aparece en consultas activas.
            await _repository.BajaLogicaAsync(institucion);

            return (true, null);
        }

        // ------------------------------------------------------------
        // LimpiarTextoOpcional (método privado utilitario)
        // ------------------------------------------------------------
        // Normaliza campos de texto opcionales (string?):
        //   - null, vacío o solo espacios en blanco -> retorna null
        //   - Texto con contenido real               -> retorna texto con Trim()
        //
        // Se usa extensamente en Institucion porque tiene muchos campos opcionales
        // (TipoInstitucion, Localidad, Domicilio, Telefono, Email).
        // Garantiza consistencia en la BD: se guarda null en vez de "" o "   ".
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
        // Convierte la entidad de dominio Institucion (Model/EF Core)
        // en un InstitucionDto (DTO de salida) para la respuesta de la API.
        //
        // RAZÓN DEL MAPEO:
        // La entidad Institucion puede tener colecciones de navegación de EF
        // (ej: ICollection<PrestadorInstitucion> Prestadores) que generarían
        // bucles infinitos de serialización JSON si se expusieran directamente.
        // El DTO rompe ese ciclo exponiendo solo los campos planos necesarios.
        //
        // private static: no usa estado de la instancia ni el repositorio.
        // Se invoca desde todos los métodos públicos que retornan datos.
        private static InstitucionDto MapearDto(
            Institucion institucion)
        {
            return new InstitucionDto
            {
                IdInstitucion =
                    institucion.IdInstitucion,
                Codigo = institucion.Codigo,
                Nombre = institucion.Nombre,
                // Los campos opcionales se copian tal cual (pueden ser null).
                TipoInstitucion =
                    institucion.TipoInstitucion,
                Localidad = institucion.Localidad,
                Domicilio = institucion.Domicilio,
                Telefono = institucion.Telefono,
                Email = institucion.Email,
                EsActivo = institucion.EsActivo
            };
        }
    }
}
