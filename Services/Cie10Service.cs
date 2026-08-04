using SSI.API.DTOs.Cie10;
using SSI.API.DTOs.Common;
using SSI.API.Interfaces;
using SSI.API.Models;

// CIE-10: Clasificación Internacional de Enfermedades, 10.ª revisión.
// Es un estándar mundial de la OMS para codificar diagnósticos médicos.
// Cada entrada tiene un Código alfanumérico (ej: "J18.9"), una Descripción
// legible ("Neumonía, no especificada") y un Capítulo opcional que agrupa
// enfermedades por categoría (ej: "Capítulo X - Enfermedades del sistema respiratorio").
// En este sistema, el CIE-10 se usa al crear una autorización para indicar
// cuál es el diagnóstico que justifica la prestación médica solicitada.

namespace SSI.API.Services
{
    // Servicio de lógica de negocio para CIE-10.
    // Implementa la interfaz ICie10Service, que es lo que el controlador conoce.
    // Esto es el patrón Repository: el servicio nunca accede a la base de datos
    // directamente; delega toda la persistencia al _repository.
    public class Cie10Service : ICie10Service
    {
        // Repositorio inyectado por el contenedor de dependencias (DI).
        // "readonly" garantiza que no se reasigna después del constructor.
        private readonly ICie10Repository _repository;

        // Constructor: ASP.NET Core inyecta automáticamente el repositorio
        // registrado en Program.cs. Así el servicio no crea sus propias instancias
        // (inversión de control).
        public Cie10Service(
            ICie10Repository repository)
        {
            _repository = repository;
        }

        // Devuelve una página de resultados CIE-10 con soporte de búsqueda.
        // El frontend consume esto para mostrar una tabla paginada.
        // Parámetros:
        //   pagina          - número de página solicitada (mínimo 1)
        //   tamanioPagina   - registros por página (entre 1 y 100)
        //   buscar          - texto libre para filtrar por código o descripción
        //   incluirInactivos - si es true, incluye los CIE-10 con EsActivo=false
        // Devuelve: PagedResponseDto<Cie10Dto> con los ítems de la página y
        //           metadatos de paginación (total de registros, total de páginas).
        public async Task<PagedResponseDto<Cie10Dto>>
            ObtenerPaginadoAsync(
                int pagina,
                int tamanioPagina,
                string? buscar,
                bool incluirInactivos)
        {
            // Sanitización de la página: si viene 0 o negativo, se fuerza a 1.
            pagina = pagina < 1 ? 1 : pagina;

            // Sanitización del tamaño: se acepta entre 1 y 100.
            // Si viene fuera de rango, se corrige automáticamente.
            // Esto evita que un cliente malicioso pida 10.000 registros en una sola llamada.
            tamanioPagina = tamanioPagina switch
            {
                < 1 => 10,
                > 100 => 100,
                _ => tamanioPagina
            };

            // El repositorio devuelve los datos crudos (entidades del modelo).
            var resultado =
                await _repository.ObtenerPaginadoAsync(
                    pagina,
                    tamanioPagina,
                    buscar,
                    incluirInactivos);

            // Cálculo del total de páginas con redondeo hacia arriba.
            // Math.Ceiling: 10 registros / 3 por página = 3.33 → 4 páginas.
            // Si no hay registros, el total de páginas es 0 (se evita división por cero).
            var totalPaginas =
                resultado.TotalRegistros == 0
                    ? 0
                    : (int)Math.Ceiling(
                        resultado.TotalRegistros /
                        (double)tamanioPagina);

            // Se proyectan las entidades de dominio (Cie10) a DTOs (Cie10Dto).
            // Un DTO (Data Transfer Object) expone solo los campos necesarios para
            // la respuesta HTTP; la entidad puede tener campos internos que no
            // deben salir al cliente.
            return new PagedResponseDto<Cie10Dto>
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

        // Busca un CIE-10 específico por su clave primaria.
        // Devuelve null si no existe (el controlador responderá 404).
        public async Task<Cie10Dto?>
            ObtenerPorIdAsync(int id)
        {
            var cie10 =
                await _repository.ObtenerPorIdAsync(id);

            // Operador ternario con patrón "is null": si no se encontró, retorna null.
            // Si existe, se convierte al DTO antes de devolverlo.
            return cie10 is null
                ? null
                : MapearDto(cie10);
        }

        // Crea un nuevo código CIE-10 en el sistema.
        // Usa el Result Pattern: devuelve una tupla (Cie10Dto? Cie10, string? Error)
        // en lugar de lanzar excepciones. Si Error es null → éxito. Si Cie10 es null → fallo.
        // El controlador inspecciona la tupla y decide el código HTTP de respuesta.
        public async Task<
            (Cie10Dto? Cie10, string? Error)>
            CrearAsync(Cie10CreateDto dto)
        {
            // Se limpia el código antes de validar para evitar duplicados
            // por espacios en blanco ("J18.9" vs " J18.9 " serían distintos sin Trim).
            var codigo = dto.Codigo.Trim();

            // Validación de unicidad: el código CIE-10 debe ser único en la tabla.
            // Si ya existe, se devuelve error sin tocar la base de datos.
            if (await _repository.ExisteCodigoAsync(
                codigo))
            {
                return (
                    null,
                    "Ya existe un CIE10 con ese código.");
            }

            // Se construye la entidad de dominio con los datos validados.
            // LimpiarTextoOpcional maneja el Capítulo que puede venir null.
            var cie10 = new Cie10
            {
                Codigo = codigo,
                Descripcion =
                    dto.Descripcion.Trim(),
                Capitulo =
                    LimpiarTextoOpcional(
                        dto.Capitulo),
                EsActivo = dto.EsActivo
            };

            // El repositorio persiste la entidad en la base de datos.
            // Después de CrearAsync, la entidad tiene el IdCie10 generado por la BD.
            await _repository.CrearAsync(cie10);

            // Se devuelve el DTO del objeto recién creado (con su nuevo Id) y null en Error.
            return (MapearDto(cie10), null);
        }

        // Actualiza los datos de un CIE-10 existente.
        // Flujo: buscar → validar existencia → validar unicidad del código → modificar → guardar.
        public async Task<
            (Cie10Dto? Cie10, string? Error)>
            ActualizarAsync(
                int id,
                Cie10UpdateDto dto)
        {
            // Primero verificamos que el registro exista.
            var cie10 =
                await _repository.ObtenerPorIdAsync(id);

            if (cie10 is null)
            {
                return (
                    null,
                    "No se encontró el CIE10.");
            }

            var codigo = dto.Codigo.Trim();

            // Al verificar unicidad en actualización, se excluye el propio registro (id).
            // Así "J18.9" puede mantenerse igual sin disparar el error de duplicado.
            if (await _repository.ExisteCodigoAsync(
                codigo,
                id))
            {
                return (
                    null,
                    "Ya existe otro CIE10 con ese código.");
            }

            // Se actualizan los campos de la entidad ya cargada en memoria.
            // Entity Framework detecta los cambios y genera el UPDATE correspondiente.
            cie10.Codigo = codigo;
            cie10.Descripcion =
                dto.Descripcion.Trim();
            cie10.Capitulo =
                LimpiarTextoOpcional(
                    dto.Capitulo);
            cie10.EsActivo = dto.EsActivo;

            await _repository.ActualizarAsync(cie10);

            return (MapearDto(cie10), null);
        }

        // Realiza la baja lógica (soft delete) de un CIE-10.
        // NUNCA se elimina físicamente el registro de la base de datos.
        // En cambio, se marca EsActivo = false y se registra la FechaBaja.
        // Esto preserva el historial y evita romper autorizaciones que ya usan ese CIE-10.
        public async Task<(bool Exito, string? Error)>
            EliminarAsync(int id)
        {
            var cie10 =
                await _repository.ObtenerPorIdAsync(id);

            if (cie10 is null)
            {
                return (
                    false,
                    "No se encontró el CIE10.");
            }

            // Guardia: no tiene sentido dar de baja algo que ya está inactivo.
            if (!cie10.EsActivo)
            {
                return (
                    false,
                    "El CIE10 ya se encuentra inactivo.");
            }

            // BajaLogicaAsync pone EsActivo = false y FechaBaja = hoy en la BD.
            // No hace DELETE SQL.
            await _repository.BajaLogicaAsync(cie10);

            return (true, null);
        }

        // Helper privado: convierte un string opcional en null si está vacío.
        // Se usa para el campo Capitulo que no es obligatorio.
        // "   " (solo espacios) también se trata como vacío.
        private static string? LimpiarTextoOpcional(
            string? texto)
        {
            return string.IsNullOrWhiteSpace(texto)
                ? null
                : texto.Trim();
        }

        // Proyección de entidad de dominio → DTO de respuesta.
        // Esta función es "static" porque no necesita acceder al estado del servicio.
        // Se usa con LINQ (.Select(MapearDto)) en ObtenerPaginadoAsync
        // y directamente en los demás métodos que retornan un único elemento.
        private static Cie10Dto MapearDto(
            Cie10 cie10)
        {
            return new Cie10Dto
            {
                IdCie10 = cie10.IdCie10,
                Codigo = cie10.Codigo,
                Descripcion = cie10.Descripcion,
                Capitulo = cie10.Capitulo,
                EsActivo = cie10.EsActivo
            };
        }
    }
}