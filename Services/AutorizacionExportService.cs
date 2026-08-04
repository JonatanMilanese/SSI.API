// Biblioteca ClosedXML: permite crear y manipular archivos Excel (.xlsx)
// desde código C# sin necesidad de tener instalado Microsoft Office.
// Funciona sobre el estándar Open XML (mismo formato que usa Excel moderno).
// Se instala con: dotnet add package ClosedXML
using ClosedXML.Excel;
using SSI.API.DTOs.Autorizaciones;
using SSI.API.Interfaces;

// AutorizacionExportService: genera un archivo Excel (.xlsx) con el listado
// de autorizaciones médicas del sistema SSI.
//
// Flujo completo:
//   1. El controlador recibe GET /autorizaciones/exportar?buscar=...&estado=...
//   2. Llama a ExportarExcelAsync de este servicio.
//   3. Este servicio descarga TODAS las autorizaciones en lotes paginados de 100.
//   4. Con ClosedXML construye en memoria un libro Excel (.xlsx).
//   5. Guarda el libro en un MemoryStream y lo convierte a byte[].
//   6. El controlador responde con el byte[] como FileContentResult,
//      Content-Type: application/vnd.openxmlformats-officedocument.spreadsheetml.sheet
//      y el header Content-Disposition: attachment; filename="Autorizaciones_20240803_142500.xlsx"
//   7. El navegador del usuario descarga el archivo automáticamente.

namespace SSI.API.Services
{
    // Servicio de exportación a Excel de autorizaciones.
    // Implementa IAutorizacionExportService.
    // Depende de IAutorizacionService (reutiliza la lógica de acceso a datos
    // y los permisos por rol ya implementados allí).
    public class AutorizacionExportService
        : IAutorizacionExportService
    {
        // Tamaño de cada "página" al descargar las autorizaciones para exportar.
        // Se hace en lotes porque traer miles de registros de una vez podría
        // agotar la memoria o el tiempo de espera del servidor.
        // Con 100 por página, si hay 1.000 autorizaciones se hacen 10 llamadas.
        private const int TamanioPaginaExportacion = 100;

        // Se inyecta el servicio de autorizaciones (no el repositorio directamente).
        // Así se reutilizan las validaciones de permisos por rol:
        //   - Afiliado solo ve SUS autorizaciones.
        //   - Prestador solo ve las autorizaciones donde ÉL es el prestador.
        //   - Empleado y Auditor ven todas.
        // El Excel generado respeta esos mismos filtros de visibilidad.
        private readonly IAutorizacionService
            _autorizacionService;

        // Constructor: DI inyecta IAutorizacionService registrado en Program.cs.
        public AutorizacionExportService(
            IAutorizacionService autorizacionService)
        {
            _autorizacionService =
                autorizacionService;
        }

        // Método principal: recopila las autorizaciones y genera el Excel.
        // Parámetros:
        //   buscar    - filtro de texto libre (nombre afiliado, número de solicitud, etc.)
        //   estado    - filtro por estado ("Pendiente", "Autorizada", "Rechazada", etc.)
        //   idUsuario - Id del usuario que solicita la exportación (para filtrar por rol)
        //   rol       - Rol del usuario ("Afiliado", "Prestador", "Empleado", "Auditor")
        //
        // Retorna: tupla con tres elementos (Result Pattern):
        //   byte[]?  Archivo       - contenido binario del .xlsx (null si hay error)
        //   string?  NombreArchivo - nombre sugerido para la descarga (null si hay error)
        //   string?  Error         - mensaje de error (null si fue exitoso)
        public async Task<(
            byte[]? Archivo,
            string? NombreArchivo,
            string? Error)>
            ExportarExcelAsync(
                string? buscar,
                string? estado,
                string idUsuario,
                string rol)
        {
            // Validaciones de seguridad: sin usuario ni rol identificados,
            // no se puede determinar qué autorizaciones puede ver quien exporta.
            if (string.IsNullOrWhiteSpace(idUsuario))
            {
                return (
                    null,
                    null,
                    "No se pudo identificar al usuario.");
            }

            if (string.IsNullOrWhiteSpace(rol))
            {
                return (
                    null,
                    null,
                    "No se pudo identificar el rol del usuario.");
            }

            // Lista acumuladora: iremos agregando los registros de cada página.
            var autorizaciones =
                new List<AutorizacionResumenDto>();

            var pagina = 1;
            var totalPaginas = 1; // Se actualiza en la primera iteración.

            // Bucle paginado: se descarga página por página hasta cubrir todas.
            // Esto se llama "paginación del servidor" y es clave para no agotar memoria.
            do
            {
                var resultado =
                    await _autorizacionService
                        .ObtenerPaginadoAsync(
                            pagina,
                            TamanioPaginaExportacion,
                            buscar,
                            estado,
                            idUsuario,
                            rol);

                // Si el servicio de autorizaciones retorna error, lo propagamos.
                if (!string.IsNullOrWhiteSpace(
                        resultado.Error))
                {
                    return (
                        null,
                        null,
                        resultado.Error);
                }

                if (resultado.Resultado is null)
                {
                    return (
                        null,
                        null,
                        "No se pudieron obtener las autorizaciones.");
                }

                // Se agregan los ítems de esta página a la lista global.
                autorizaciones.AddRange(
                    resultado.Resultado.Items);

                // Se actualiza el total de páginas (viene del resultado paginado).
                totalPaginas =
                    resultado.Resultado.TotalPaginas;

                pagina++;
            }
            while (pagina <= totalPaginas); // Continuar hasta la última página.

            // Con todos los registros en memoria, se genera el archivo Excel.
            var archivo =
                GenerarExcel(
                    autorizaciones,
                    buscar,
                    estado);

            // Nombre del archivo con timestamp para evitar colisiones de caché en el navegador.
            // Formato: "Autorizaciones_20240803_142500.xlsx"
            var fecha =
                DateTime.Now.ToString(
                    "yyyyMMdd_HHmmss");

            var nombreArchivo =
                $"Autorizaciones_{fecha}.xlsx";

            // Retorno exitoso: byte[] del Excel, nombre del archivo, sin error.
            return (
                archivo,
                nombreArchivo,
                null);
        }

        // Construye el libro Excel en memoria usando ClosedXML.
        // Retorna un byte[] que representa el archivo .xlsx completo.
        // Se devuelve byte[] (no Stream) porque es más fácil de manejar
        // en la respuesta HTTP del controlador.
        private static byte[] GenerarExcel(
            List<AutorizacionResumenDto> autorizaciones,
            string? buscar,
            string? estado)
        {
            // XLWorkbook: el "libro" Excel (archivo .xlsx).
            // "using" garantiza que se libere la memoria al salir del bloque,
            // incluso si ocurre una excepción (patrón IDisposable).
            using var libro =
                new XLWorkbook();

            // Se crea la hoja de cálculo dentro del libro.
            // Un .xlsx puede tener múltiples hojas; aquí solo usamos una.
            var hoja =
                libro.Worksheets.Add(
                    "Autorizaciones");

            // Filas 1-5: encabezado del informe (título, fecha, filtros, total).
            CrearEncabezadoInforme(
                hoja,
                autorizaciones.Count,
                buscar,
                estado);

            // Fila 6: encabezados de las columnas de la tabla (negrita, gris).
            CrearEncabezadosTabla(hoja);

            // Los datos empiezan en la fila 7 (después del encabezado y los títulos de columna).
            var fila = 7;

            // Por cada autorización, se escribe una fila en la hoja.
            // hoja.Cell(fila, columna).Value asigna el valor a una celda.
            foreach (var item in autorizaciones)
            {
                hoja.Cell(fila, 1).Value =
                    item.NumeroSolicitud;       // Ej: "SOL-2024-00123"

                hoja.Cell(fila, 2).Value =
                    item.NumeroAutorizacion;    // Ej: "AUT-2024-00045" (puede estar vacío si está pendiente)

                hoja.Cell(fila, 3).Value =
                    item.NumeroAfiliado;        // Número de carnet del afiliado

                hoja.Cell(fila, 4).Value =
                    item.NombreAfiliado;        // "García, Juan"

                hoja.Cell(fila, 5).Value =
                    item.NombrePrestador;       // "Dr. López, Carlos"

                hoja.Cell(fila, 6).Value =
                    item.CodigoPrestacion;      // Código del nomenclador (ej: "28-01-001")

                hoja.Cell(fila, 7).Value =
                    item.DescripcionPrestacion; // "Consulta cardiológica"

                hoja.Cell(fila, 8).Value =
                    item.Cantidad;              // Número de sesiones/unidades

                hoja.Cell(fila, 9).Value =
                    item.FechaSolicitud;        // DateTime; se formatea en AplicarFormatoTabla

                hoja.Cell(fila, 10).Value =
                    item.Estado;               // "Pendiente", "Autorizada", "Rechazada", etc.

                hoja.Cell(fila, 11).Value =
                    item.EsUrgente
                        ? "Sí"
                        : "No";               // Booleano convertido a texto legible

                fila++;
            }

            // Aplica estilos, anchos de columna, tabla Excel con filtros, etc.
            AplicarFormatoTabla(
                hoja,
                fila - 1); // fila-1 porque ya incrementó una vez de más al salir del foreach

            // MemoryStream: buffer en memoria donde ClosedXML escribe el archivo .xlsx.
            // "using" libera la memoria al terminar.
            using var memoria =
                new MemoryStream();

            // SaveAs escribe el libro completo en el MemoryStream en formato .xlsx (Open XML).
            libro.SaveAs(memoria);

            // ToArray() convierte el MemoryStream a byte[].
            // Esto es lo que el controlador envía como cuerpo de la respuesta HTTP.
            return memoria.ToArray();
        }

        // Escribe las filas 1-5 del Excel: título del sistema, nombre del reporte,
        // fecha de generación, filtros aplicados y total de registros.
        // Las celdas se fusionan para ocupar toda la fila (A1:K1, etc.).
        private static void CrearEncabezadoInforme(
            IXLWorksheet hoja,
            int cantidadRegistros,
            string? buscar,
            string? estado)
        {
            // Fila 1: título del sistema, fusionado en toda la fila, fuente grande y negrita.
            hoja.Cell("A1").Value =
                "SISTEMA DE SALUD INTEGRAL";

            // Merge combina las celdas A1 a K1 en una sola celda visual.
            hoja.Range("A1:K1").Merge();

            // Fila 2: nombre del reporte.
            hoja.Cell("A2").Value =
                "Listado de autorizaciones";

            hoja.Range("A2:K2").Merge();

            // Fila 3: fecha y hora de generación del Excel.
            // Útil para saber qué tan "fresco" es el reporte.
            hoja.Cell("A3").Value =
                $"Fecha de generación: " +
                $"{DateTime.Now:dd/MM/yyyy HH:mm}";

            hoja.Range("A3:K3").Merge();

            // Fila 4 izquierda: filtro de texto aplicado (o "Todos" si no se filtró).
            hoja.Cell("A4").Value =
                $"Filtro de búsqueda: " +
                $"{MostrarFiltro(buscar)}";

            hoja.Range("A4:F4").Merge();

            // Fila 4 derecha: estado filtrado (o "Todos").
            hoja.Cell("G4").Value =
                $"Estado: {MostrarFiltro(estado)}";

            hoja.Range("G4:K4").Merge();

            // Fila 5: cantidad total de registros en el Excel.
            hoja.Cell("A5").Value =
                $"Total de registros: " +
                $"{cantidadRegistros}";

            hoja.Range("A5:K5").Merge();

            // Estilos del encabezado: negrita y tamaño grande para el título.
            hoja.Range("A1:K1")
                .Style.Font.Bold = true;

            hoja.Range("A1:K1")
                .Style.Font.FontSize = 16;

            hoja.Range("A2:K2")
                .Style.Font.Bold = true;

            hoja.Range("A2:K2")
                .Style.Font.FontSize = 13;

            // Alineación centrada para todas las filas del encabezado.
            hoja.Range("A1:K5")
                .Style.Alignment.Horizontal =
                    XLAlignmentHorizontalValues.Center;

            hoja.Range("A1:K5")
                .Style.Alignment.Vertical =
                    XLAlignmentVerticalValues.Center;
        }

        // Escribe la fila 6: los encabezados de cada columna de datos.
        // Se aplica fondo gris, negrita y borde inferior para diferenciarlos de los datos.
        private static void CrearEncabezadosTabla(
            IXLWorksheet hoja)
        {
            // Array con los títulos de las 11 columnas del Excel.
            var encabezados =
                new[]
                {
                    "N.º solicitud",       // col 1
                    "N.º autorización",    // col 2
                    "N.º afiliado",        // col 3
                    "Afiliado",            // col 4
                    "Prestador",           // col 5
                    "Código prestación",   // col 6
                    "Prestación",          // col 7
                    "Cantidad",            // col 8
                    "Fecha solicitud",     // col 9
                    "Estado",              // col 10
                    "Urgente"              // col 11
                };

            // Se escribe cada encabezado en la celda correspondiente de la fila 6.
            for (
                var columna = 1;
                columna <= encabezados.Length;
                columna++)
            {
                hoja.Cell(6, columna).Value =
                    encabezados[columna - 1];
            }

            // Se crea un rango para aplicar el estilo a toda la fila de encabezados.
            var rango =
                hoja.Range(
                    6,   // fila inicio
                    1,   // columna inicio
                    6,   // fila fin
                    encabezados.Length); // columna fin (11)

            // Negrita, centrado y fondo gris para distinguir del resto.
            rango.Style.Font.Bold = true;

            rango.Style.Alignment.Horizontal =
                XLAlignmentHorizontalValues.Center;

            rango.Style.Alignment.Vertical =
                XLAlignmentVerticalValues.Center;

            rango.Style.Fill.BackgroundColor =
                XLColor.LightGray;

            rango.Style.Border.BottomBorder =
                XLBorderStyleValues.Thin;
        }

        // Aplica formato visual y funcional a la tabla de datos:
        //   - CreateTable: convierte el rango en una "tabla Excel" con filtros automáticos.
        //   - Formato de fecha en la columna 9 (FechaSolicitud).
        //   - Anchos de columna ajustados para la legibilidad del contenido.
        //   - FreezeRows: congela las primeras 6 filas (encabezado + títulos).
        //     Al hacer scroll hacia abajo, los títulos quedan siempre visibles.
        //   - Orientación horizontal (Landscape) para imprimir bien.
        //   - FitToPages(1, 0): al imprimir, ajusta el ancho a 1 página (alto libre).
        private static void AplicarFormatoTabla(
            IXLWorksheet hoja,
            int ultimaFila)
        {
            // Solo se crea la tabla si hay al menos una fila de datos (fila 7 en adelante).
            if (ultimaFila >= 7)
            {
                // CreateTable convierte el rango en una tabla Excel con:
                //   - Filtros desplegables en los encabezados.
                //   - Filas alternadas con color (según tema de Excel).
                //   - Nombre para referencia en fórmulas.
                var rangoDatos =
                    hoja.Range(
                        6,          // desde fila de encabezados
                        1,
                        ultimaFila, // hasta la última fila de datos
                        11);

                rangoDatos.CreateTable(
                    "TablaAutorizaciones");

                // Formato de fecha para la columna 9 (FechaSolicitud).
                // Sin esto, Excel muestra el número serial de la fecha en lugar de la fecha legible.
                hoja.Range(
                        7,          // primera fila de datos
                        9,          // columna FechaSolicitud
                        ultimaFila,
                        9)
                    .Style.DateFormat.Format =
                        "dd/MM/yyyy HH:mm";
            }

            // Anchos de columna en caracteres aprox. (ClosedXML usa unidades similares a Excel).
            hoja.Column(1).Width = 20;  // N.º solicitud
            hoja.Column(2).Width = 20;  // N.º autorización
            hoja.Column(3).Width = 16;  // N.º afiliado
            hoja.Column(4).Width = 28;  // Afiliado (nombre largo)
            hoja.Column(5).Width = 28;  // Prestador (nombre largo)
            hoja.Column(6).Width = 18;  // Código prestación
            hoja.Column(7).Width = 42;  // Descripción prestación (texto largo)
            hoja.Column(8).Width = 12;  // Cantidad
            hoja.Column(9).Width = 20;  // Fecha solicitud
            hoja.Column(10).Width = 24; // Estado
            hoja.Column(11).Width = 12; // Urgente

            // FreezeRows(6): las primeras 6 filas quedan "congeladas" al hacer scroll vertical.
            // Así siempre se ven los títulos y el encabezado del informe.
            hoja.SheetView.FreezeRows(6);

            // Alineación vertical centrada y texto con salto de línea para toda la hoja.
            hoja.RangeUsed()
                .Style.Alignment.Vertical =
                    XLAlignmentVerticalValues.Center;

            hoja.RangeUsed()
                .Style.Alignment.WrapText = true;

            // Orientación horizontal para que quepan bien las 11 columnas al imprimir.
            hoja.PageSetup.PageOrientation =
                XLPageOrientation.Landscape;

            // FitToPages(1, 0): ajusta el ancho al imprimible en 1 página.
            // El segundo parámetro 0 significa "alto libre" (puede ocupar N páginas verticales).
            hoja.PageSetup.FitToPages(
                1,
                0);
        }

        // Helper: convierte null o cadena vacía en "Todos" para mostrar en el encabezado.
        // Así el usuario puede ver en el Excel qué filtros tenía activos al exportar.
        private static string MostrarFiltro(
            string? valor)
        {
            return string.IsNullOrWhiteSpace(valor)
                ? "Todos"
                : valor.Trim();
        }
    }
}
