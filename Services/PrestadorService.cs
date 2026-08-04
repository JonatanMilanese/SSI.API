// ============================================================
// PrestadorService.cs
// Servicio de lógica de negocio para la entidad Prestador.
//
// Un Prestador es un PROFESIONAL DE LA SALUD (médico, especialista,
// laboratorio, etc.) que brinda servicios médicos (Prestaciones)
// a los afiliados de la obra social.
//
// Propiedades clave de un Prestador:
//   - Codigo:                 identificador alfanumérico único (ej: "PRE0001")
//   - Nombre:                 nombre completo del profesional o razón social
//   - Cuit:                   identificación impositiva (requerida para facturación)
//   - Matricula:              número de matrícula profesional habilitante
//   - EspecialidadPrincipal:  especialidad médica (ej: "Cardiología", "Pediatría")
//   - Email / Telefono / Domicilio / Localidad: datos de contacto y ubicación
//
// Relaciones con otras entidades:
//   - PrestadorInstitucion: tabla intermedia que vincula al Prestador con las
//     Instituciones (clínicas/laboratorios) donde trabaja.
//   - PrestadorPrestacion:  tabla intermedia que indica qué Prestaciones
//     puede brindar este Prestador.
//
// Este servicio implementa IPrestadorService y solo llama al repositorio.
// NUNCA accede a la base de datos directamente.
// ============================================================

using SSI.API.DTOs.Common;
using SSI.API.DTOs.Prestadores;
using SSI.API.Interfaces;
using SSI.API.Models;

namespace SSI.API.Services
{
    // Implementa IPrestadorService (contrato definido en Interfaces/).
    // Registrado en Program.cs con AddScoped para inyección de dependencias.
    public class PrestadorService : IPrestadorService
    {
        // Repositorio de prestadores inyectado por constructor.
        // El uso de la interfaz IPrestadorRepository (no la clase concreta)
        // permite desacoplar el servicio de la implementación real de BD,
        // facilitando los tests unitarios con mocks.
        private readonly IPrestadorRepository _repository;

        // Constructor: ASP.NET Core inyecta la implementación registrada
        // para IPrestadorRepository al crear este servicio.
        public PrestadorService(
            IPrestadorRepository repository)
        {
            _repository = repository;
        }

        // ------------------------------------------------------------
        // ObtenerPaginadoAsync
        // ------------------------------------------------------------
        // Devuelve una página de prestadores con soporte de búsqueda
        // y filtrado por estado activo/inactivo.
        //
        // Parámetros:
        //   pagina           - número de página (1-based; <1 se corrige a 1)
        //   tamanioPagina    - registros por página (1-100; fuera de rango se corrige)
        //   buscar           - texto para filtrar por nombre/código/especialidad (nullable)
        //   incluirInactivos - si true, incluye prestadores con EsActivo=false
        //
        // Retorna: PagedResponseDto<PrestadorDto> con items y metadatos de paginación
        public async Task<PagedResponseDto<PrestadorDto>>
            ObtenerPaginadoAsync(
                int pagina,
                int tamanioPagina,
                string? buscar,
                bool incluirInactivos)
        {
            // Corrección del número de página: valores menores a 1 no son válidos.
            pagina = pagina < 1 ? 1 : pagina;

            // Switch expression para normalizar el tamaño de página.
            // Protege la API de solicitudes abusivas (ej: tamanioPagina=99999)
            // que traerían toda la tabla a memoria.
            tamanioPagina = tamanioPagina switch
            {
                < 1 => 10,
                > 100 => 100,
                _ => tamanioPagina
            };

            // El repositorio ejecuta la consulta paginada contra la BD.
            // Devuelve los items de la página + el total de registros (para calcular páginas).
            var resultado =
                await _repository.ObtenerPaginadoAsync(
                    pagina,
                    tamanioPagina,
                    buscar,
                    incluirInactivos);

            // Total de páginas: división con techo para incluir la última página incompleta.
            // Si hay 0 registros, totalPaginas = 0 (evita división por cero).
            var totalPaginas = resultado.TotalRegistros == 0
                ? 0
                : (int)Math.Ceiling(
                    resultado.TotalRegistros /
                    (double)tamanioPagina);

            // Retorna el DTO paginado. Cada Prestador se convierte a PrestadorDto
            // mediante MapearDto (nunca se expone la entidad de dominio directamente).
            return new PagedResponseDto<PrestadorDto>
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
        // Busca un prestador por su ID primario (IdPrestador).
        //
        // Retorna:
        //   PrestadorDto  - si se encontró el prestador
        //   null          - si no existe (el controlador devuelve 404 Not Found)
        public async Task<PrestadorDto?> ObtenerPorIdAsync(
            int id)
        {
            var prestador =
                await _repository.ObtenerPorIdAsync(id);

            // Si el repositorio devuelve null, el prestador no existe.
            // Si existe, se mapea de entidad a DTO antes de retornar.
            return prestador is null
                ? null
                : MapearDto(prestador);
        }

        // ------------------------------------------------------------
        // CrearAsync — RESULT PATTERN
        // ------------------------------------------------------------
        // Registra un nuevo prestador en el sistema.
        //
        // RESULT PATTERN: retorna una tupla en lugar de lanzar excepciones
        // para errores de negocio:
        //   - Prestador: DTO del prestador creado (null si hubo error)
        //   - Error:     mensaje de error (null si el proceso fue exitoso)
        //
        // Recibe: PrestadorCreateDto — DTO de entrada específico para la creación.
        //   Contiene solo los campos que el cliente debe proveer.
        public async Task<
            (PrestadorDto? Prestador, string? Error)>
            CrearAsync(PrestadorCreateDto dto)
        {
            // Sanitización del código: se eliminan espacios antes de validar.
            var codigo = dto.Codigo.Trim();

            // VALIDACIÓN: El código del prestador debe ser único.
            // El código es el identificador de negocio (ej: "PRE0001"),
            // distinto del IdPrestador que es la PK técnica autoincremental.
            if (await _repository.ExisteCodigoAsync(codigo))
            {
                return (
                    null,
                    "Ya existe un prestador con ese código.");
            }

            // CONSTRUCCIÓN DE LA ENTIDAD: se arma el objeto de dominio Prestador
            // a partir del DTO de entrada. Se aplica Trim() en todos los strings
            // obligatorios para evitar espacios sobrantes en la BD.
            var prestador = new Prestador
            {
                Codigo = codigo,
                Nombre = dto.Nombre.Trim(),
                // CUIT: identificación impositiva de 11 dígitos (ej: "20-12345678-5").
                // Necesaria para que la obra social le facture las prestaciones al prestador.
                Cuit = dto.Cuit.Trim(),
                // Matricula: número de matrícula profesional que habilita al prestador
                // para ejercer su especialidad (otorgada por el colegio profesional).
                Matricula = dto.Matricula.Trim(),
                // EspecialidadPrincipal: determina qué tipo de prestaciones puede ofrecer.
                // Ej: "Cardiología" -> puede hacer ecocardiogramas, ergometrías, etc.
                EspecialidadPrincipal =
                    dto.EspecialidadPrincipal.Trim(),
                Email = dto.Email.Trim(),
                Telefono = dto.Telefono.Trim(),
                Domicilio = dto.Domicilio.Trim(),
                // Localidad es opcional (nullable). LimpiarTextoOpcional
                // devuelve null si el valor es vacío o solo espacios.
                Localidad =
                    LimpiarTextoOpcional(dto.Localidad),
                EsActivo = dto.EsActivo,
                // Si no se informa FechaAlta, se usa el día de hoy.
                FechaAlta = dto.FechaAlta ?? DateTime.Today,
                // FechaBaja se inicializa en null: el prestador está activo al crearse.
                FechaBaja = null
            };

            // Persiste el nuevo prestador en la BD a través del repositorio.
            await _repository.CrearAsync(prestador);

            // Éxito: retorna el DTO mapeado con Error = null.
            return (MapearDto(prestador), null);
        }

        // ------------------------------------------------------------
        // ActualizarAsync — RESULT PATTERN
        // ------------------------------------------------------------
        // Modifica los datos de un prestador existente.
        //
        // Errores posibles:
        //   - Prestador no encontrado (id inexistente)
        //   - Código duplicado con otro prestador diferente
        //
        // Recibe: id del prestador a modificar + PrestadorUpdateDto
        //   (DTO de actualización; incluye campos como FechaAlta y FechaBaja
        //   que no están en CreateDto porque el cliente no los setea al crear)
        public async Task<
            (PrestadorDto? Prestador, string? Error)>
            ActualizarAsync(
                int id,
                PrestadorUpdateDto dto)
        {
            // PASO 1: Verificar existencia del prestador.
            // Se carga la entidad para que EF Core la rastree (tracked entity),
            // de modo que ActualizarAsync detecte los cambios automáticamente.
            var prestador =
                await _repository.ObtenerPorIdAsync(id);

            if (prestador is null)
            {
                return (
                    null,
                    "No se encontró el prestador.");
            }

            var codigo = dto.Codigo.Trim();

            // VALIDACIÓN: Unicidad del código excluyendo el propio registro.
            // El 'id' como segundo parámetro le dice al repositorio que ignore
            // este prestador al buscar duplicados, para que el prestador pueda
            // "actualizarse a sí mismo" sin conflicto de código.
            if (await _repository.ExisteCodigoAsync(
                codigo,
                id))
            {
                return (
                    null,
                    "Ya existe otro prestador con ese código.");
            }

            // ACTUALIZACIÓN DE CAMPOS: se sobreescriben los valores de la entidad
            // rastreada por EF Core con los valores del DTO.
            prestador.Codigo = codigo;
            prestador.Nombre = dto.Nombre.Trim();
            prestador.Cuit = dto.Cuit.Trim();
            prestador.Matricula = dto.Matricula.Trim();
            prestador.EspecialidadPrincipal =
                dto.EspecialidadPrincipal.Trim();
            prestador.Email = dto.Email.Trim();
            prestador.Telefono = dto.Telefono.Trim();
            prestador.Domicilio = dto.Domicilio.Trim();
            prestador.Localidad =
                LimpiarTextoOpcional(dto.Localidad);
            prestador.EsActivo = dto.EsActivo;
            prestador.FechaAlta = dto.FechaAlta;
            prestador.FechaBaja = dto.FechaBaja;

            // LÓGICA DE CONSISTENCIA EsActivo / FechaBaja:
            // Un prestador activo no puede tener FechaBaja -> se limpia.
            // Un prestador inactivo sin FechaBaja recibe fecha de hoy (??= solo asigna si null).
            // Esto garantiza coherencia en el campo de auditoría FechaBaja.
            if (prestador.EsActivo)
            {
                prestador.FechaBaja = null;
            }
            else
            {
                prestador.FechaBaja ??= DateTime.Today;
            }

            // Persiste los cambios en la BD mediante el repositorio.
            await _repository.ActualizarAsync(prestador);

            return (MapearDto(prestador), null);
        }

        // ------------------------------------------------------------
        // EliminarAsync — BAJA LÓGICA (Soft Delete)
        // ------------------------------------------------------------
        // Desactiva un prestador del sistema. NO realiza DELETE físico.
        //
        // POR QUÉ SOFT DELETE EN PRESTADORES:
        // Un prestador puede tener autorizaciones históricas donde él figuró
        // como el profesional que brindaría el servicio. Si se borrara físicamente,
        // esas autorizaciones quedarían con una referencia inválida (FK rota)
        // o se borrarían en cascada, perdiendo el historial de atenciones.
        // Con soft delete se preserva la integridad referencial y el historial.
        //
        // Retorna (bool Exito, string? Error):
        //   (true, null)     -> baja lógica exitosa
        //   (false, mensaje) -> error: no encontrado o ya inactivo
        public async Task<(bool Exito, string? Error)>
            EliminarAsync(int id)
        {
            var prestador =
                await _repository.ObtenerPorIdAsync(id);

            // Si no existe, se informa error (equivalente a 404 en el controlador).
            if (prestador is null)
            {
                return (
                    false,
                    "No se encontró el prestador.");
            }

            // IDEMPOTENCIA: si ya está inactivo, la operación no tiene sentido.
            // Se devuelve error descriptivo para que el cliente entienda el estado.
            if (!prestador.EsActivo)
            {
                return (
                    false,
                    "El prestador ya se encuentra inactivo.");
            }

            // BajaLogicaAsync en el repositorio implementa el soft delete:
            // pone EsActivo=false y FechaBaja=hoy, luego guarda en la BD.
            // NO ejecuta DELETE FROM en la tabla.
            await _repository.BajaLogicaAsync(prestador);

            return (true, null);
        }

        // ------------------------------------------------------------
        // LimpiarTextoOpcional (método privado utilitario)
        // ------------------------------------------------------------
        // Normaliza campos de texto opcionales (string?):
        //   - null, vacío o solo espacios -> retorna null
        //   - Texto con contenido          -> retorna texto con Trim()
        //
        // Se usa para Localidad, que es un campo opcional en Prestador.
        // Garantiza que la BD guarde null en lugar de strings vacíos o
        // con solo espacios en blanco, manteniendo la consistencia de datos.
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
        // Convierte la entidad de dominio Prestador (Model/EF Core)
        // en un PrestadorDto (DTO de salida) para la respuesta de la API.
        //
        // RAZÓN DEL MAPEO:
        // La entidad Prestador puede tener colecciones de navegación de EF
        // (PrestadorInstituciones, PrestadorPrestaciones) que no deben
        // exponerse en la respuesta de la API de listado/detalle básico.
        // El DTO define exactamente el contrato de la API y lo mantiene
        // estable aunque la entidad interna evolucione.
        //
        // private static: no necesita estado de la instancia ni el repositorio.
        // Se llama desde los 4 métodos públicos de lectura/escritura.
        private static PrestadorDto MapearDto(
            Prestador prestador)
        {
            return new PrestadorDto
            {
                IdPrestador = prestador.IdPrestador,
                Codigo = prestador.Codigo,
                Nombre = prestador.Nombre,
                Cuit = prestador.Cuit,
                Matricula = prestador.Matricula,
                EspecialidadPrincipal =
                    prestador.EspecialidadPrincipal,
                Email = prestador.Email,
                Telefono = prestador.Telefono,
                Domicilio = prestador.Domicilio,
                Localidad = prestador.Localidad,
                EsActivo = prestador.EsActivo,
                FechaAlta = prestador.FechaAlta,
                FechaBaja = prestador.FechaBaja
            };
        }
    }
}
