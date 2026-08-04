// Biblioteca QuestPDF: permite generar documentos PDF desde código C#
// usando una API fluida (Fluent API) basada en lambdas.
// No requiere Acrobat ni librerías nativas; es 100% .NET.
// Se instala con: dotnet add package QuestPDF
// La licencia community es gratuita para proyectos de uso educativo/interno.
using QuestPDF.Fluent;
// QuestPDF.Helpers: constantes útiles como PageSizes (A4, Letter...) y Fonts (Arial, etc.)
using QuestPDF.Helpers;
// QuestPDF.Infrastructure: interfaces base como IContainer, necesarias para definir secciones.
using QuestPDF.Infrastructure;
using SSI.API.DTOs.Autorizaciones;
using SSI.API.Interfaces;

// AutorizacionTicketService: genera un comprobante PDF (ticket) para una autorización médica.
//
// ¿Qué es el ticket?
// Es un documento formal que el afiliado o el prestador pueden imprimir o guardar
// como comprobante de que existe una autorización vigente para una prestación.
// Contiene: datos del afiliado, prestador, institución, prestación, diagnóstico CIE-10,
// importes de coseguro, fechas de vigencia y estado actual de la autorización.
//
// Flujo completo:
//   1. El controlador recibe GET /autorizaciones/{id}/ticket
//   2. Llama a GenerarTicketPdfAsync de este servicio.
//   3. Se obtiene la autorización completa desde IAutorizacionService
//      (respetando los permisos por rol).
//   4. Con QuestPDF se construye el documento PDF en memoria.
//   5. GeneratePdf() retorna un byte[].
//   6. El controlador responde con:
//      Content-Type: application/pdf
//      Content-Disposition: attachment; filename="Ticket_AUT-2024-00045.pdf"
//   7. El navegador descarga (o abre) el PDF.

namespace SSI.API.Services
{
    // Servicio de generación de tickets PDF para autorizaciones individuales.
    // Implementa IAutorizacionTicketService.
    // Depende de IAutorizacionService para obtener los datos de la autorización,
    // heredando así toda la lógica de permisos por rol ya implementada.
    public class AutorizacionTicketService
        : IAutorizacionTicketService
    {
        // Se inyecta el servicio de autorizaciones (no el repositorio directamente).
        // Al usar IAutorizacionService, se respetan los filtros de visibilidad:
        //   - Un Afiliado solo puede descargar el ticket de SUS autorizaciones.
        //   - Un Prestador solo puede ver las autorizaciones donde ÉL es el prestador.
        //   - Empleado y Auditor pueden ver todas.
        // Si no se usara el servicio y se fuera directo al repositorio,
        // se rompería esta seguridad.
        private readonly IAutorizacionService
            _autorizacionService;

        // Constructor: DI inyecta IAutorizacionService.
        public AutorizacionTicketService(
            IAutorizacionService autorizacionService)
        {
            _autorizacionService =
                autorizacionService;
        }

        // Método principal: genera el PDF del ticket para una autorización específica.
        // Parámetros:
        //   idAutorizacion - clave primaria de la autorización a imprimir
        //   idUsuario      - Id del usuario que solicita el ticket (para control de acceso)
        //   rol            - Rol del usuario ("Afiliado", "Prestador", "Empleado", "Auditor")
        //
        // Retorna Result Pattern: tupla con tres valores:
        //   byte[]?  Archivo       - contenido binario del PDF (null si hay error)
        //   string?  NombreArchivo - nombre sugerido para la descarga (null si hay error)
        //   string?  Error         - mensaje de error (null si fue exitoso)
        public async Task<(
            byte[]? Archivo,
            string? NombreArchivo,
            string? Error)>
            GenerarTicketPdfAsync(
                int idAutorizacion,
                string idUsuario,
                string rol)
        {
            // Validación básica del Id: debe ser un entero positivo.
            if (idAutorizacion <= 0)
            {
                return (
                    null,
                    null,
                    "El identificador de la autorización no es válido.");
            }

            // Validaciones de seguridad: sin identidad del usuario no se puede
            // determinar si tiene permiso para ver esta autorización.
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

            /*
             * Se reutiliza el servicio existente.
             * Así se respetan exactamente los permisos
             * por Afiliado, Prestador, Empleado y Auditor.
             */
            // ObtenerPorIdAsync del servicio de autorizaciones aplica los filtros
            // de rol: si el Afiliado intenta ver una autorización de otro afiliado,
            // el servicio devolverá un error o null.
            var resultado =
                await _autorizacionService
                    .ObtenerPorIdAsync(
                        idAutorizacion,
                        idUsuario,
                        rol);

            // Si el servicio retornó un error (ej: "No tiene permisos"), lo propagamos.
            if (!string.IsNullOrWhiteSpace(
                    resultado.Error))
            {
                return (
                    null,
                    null,
                    resultado.Error);
            }

            // Si la autorización no existe (fue borrada o nunca existió).
            if (resultado.Autorizacion is null)
            {
                return (
                    null,
                    null,
                    "No se encontró la autorización.");
            }

            var autorizacion =
                resultado.Autorizacion;

            // Se genera el PDF en memoria con QuestPDF.
            // GenerarPdf retorna byte[] (el contenido binario del archivo .pdf).
            var archivo =
                GenerarPdf(autorizacion);

            // Nombre del archivo: se prefiere el número de autorización (más descriptivo).
            // Si aún no tiene número de autorización (está pendiente), se usa el de solicitud.
            // Ej: "Ticket_AUT-2024-00045.pdf" o "Ticket_SOL-2024-00123.pdf"
            var numeroArchivo =
                !string.IsNullOrWhiteSpace(
                    autorizacion.NumeroAutorizacion)
                    ? autorizacion.NumeroAutorizacion
                    : autorizacion.NumeroSolicitud;

            // LimpiarNombreArchivo elimina caracteres inválidos en nombres de archivo
            // (como /, \, :, *, ?, ", <, >, |) que el sistema operativo no permite.
            numeroArchivo =
                LimpiarNombreArchivo(
                    numeroArchivo);

            var nombreArchivo =
                $"Ticket_{numeroArchivo}.pdf";

            return (
                archivo,
                nombreArchivo,
                null);
        }

        // Construye el documento PDF usando la Fluent API de QuestPDF.
        // La estructura de QuestPDF es declarativa:
        //   Document.Create → Page → Header / Content / Footer
        // Cada sección recibe un IContainer que actúa como bloque de construcción.
        // El método GeneratePdf() procesa el árbol de contenido y produce el PDF binario.
        private static byte[] GenerarPdf(
            AutorizacionDto autorizacion)
        {
            // Document.Create recibe una lambda que define el contenido del documento.
            var documento =
                Document.Create(container =>
                {
                    // Un documento puede tener múltiples páginas con distinto formato.
                    // Aquí solo hay una configuración de página (A4 estándar).
                    container.Page(page =>
                    {
                        // Tamaño A4: 210 x 297 mm. Es el estándar en Argentina.
                        page.Size(PageSizes.A4);

                        // Márgenes de 35 puntos en todos los lados (aprox. 12 mm).
                        page.Margin(35);

                        // Estilo de texto por defecto: Arial 10pt para todo el documento.
                        // Los estilos específicos en secciones sobreescriben este.
                        page.DefaultTextStyle(
                            x => x
                                .FontSize(10)
                                .FontFamily(
                                    Fonts.Arial));

                        // Header: se repite en cada página si el PDF tiene más de una.
                        // Contiene el logo/nombre del sistema, el estado y los números.
                        page.Header()
                            .Element(
                                encabezado =>
                                    CrearEncabezado(
                                        encabezado,
                                        autorizacion));

                        // Content: el cuerpo principal del ticket.
                        // Contiene las secciones de afiliado, prestador, prestación,
                        // cobertura, fechas y observaciones.
                        page.Content()
                            .PaddingVertical(15)
                            .Element(
                                contenido =>
                                    CrearContenido(
                                        contenido,
                                        autorizacion));

                        // Footer: se repite en cada página.
                        // Contiene el nombre del sistema y el número de página.
                        page.Footer()
                            .Element(
                                pie =>
                                    CrearPiePagina(
                                        pie,
                                        autorizacion));
                    });
                });

            // GeneratePdf() ejecuta el renderizado y retorna el PDF como byte[].
            // Todo ocurre en memoria; no se escribe ningún archivo en disco.
            return documento.GeneratePdf();
        }

        // Construye el encabezado del ticket: aparece en la parte superior de cada página.
        // Estructura:
        //   [Izquierda] Nombre del sistema + subtítulo
        //   [Derecha]   Estado de la autorización (color según estado) + fecha de emisión
        //   [Separador] Línea horizontal azul
        //   [Abajo]     N.º de solicitud y N.º de autorización destacados
        private static void CrearEncabezado(
            IContainer container,
            AutorizacionDto autorizacion)
        {
            // Column: apila los elementos verticalmente.
            // Spacing(6): 6 puntos de espacio entre cada ítem.
            container.Column(column =>
            {
                column.Spacing(6);

                // Primera fila: dos columnas (izquierda y derecha).
                column.Item()
                    .Row(row =>
                    {
                        // RelativeItem: ocupa el espacio proporcional restante.
                        row.RelativeItem()
                            .Column(left =>
                            {
                                // Nombre del sistema en azul oscuro, grande y negrita.
                                left.Item()
                                    .Text(
                                        "SISTEMA DE SALUD INTEGRAL")
                                    .Bold()
                                    .FontSize(18)
                                    .FontColor(
                                        Colors.Blue.Darken2);

                                // Subtítulo explicativo del documento.
                                left.Item()
                                    .Text(
                                        "Comprobante de autorización médica")
                                    .SemiBold()
                                    .FontSize(12);
                            });

                        // ConstantItem(175): columna de ancho fijo en puntos.
                        row.ConstantItem(175)
                            .AlignRight()
                            .Column(right =>
                            {
                                // Estado de la autorización con color semafórico.
                                // ObtenerColorEstado devuelve verde/rojo/gris/naranja/azul.
                                right.Item()
                                    .AlignRight()
                                    .Text(
                                        autorizacion.Estado)
                                    .Bold()
                                    .FontSize(13)
                                    .FontColor(
                                        ObtenerColorEstado(
                                            autorizacion.Estado));

                                // Fecha y hora de emisión del comprobante (no de la autorización).
                                right.Item()
                                    .AlignRight()
                                    .Text(
                                        $"Emitido: " +
                                        $"{DateTime.Now:dd/MM/yyyy HH:mm}")
                                    .FontSize(9)
                                    .FontColor(
                                        Colors.Grey.Darken1);
                            });
                    });

                // Línea separadora horizontal de color azul oscuro.
                column.Item()
                    .PaddingTop(4)
                    .LineHorizontal(1)
                    .LineColor(
                        Colors.Blue.Darken2);

                // Fila inferior del encabezado: números de solicitud y autorización
                // en cajas destacadas (fondo gris con borde) para que sean muy visibles.
                column.Item()
                    .PaddingTop(4)
                    .Row(row =>
                    {
                        row.RelativeItem()
                            .Element(c =>
                                CampoDestacado(
                                    c,
                                    "N.º de solicitud",
                                    MostrarTexto(
                                        autorizacion
                                            .NumeroSolicitud)));

                        row.RelativeItem()
                            .Element(c =>
                                CampoDestacado(
                                    c,
                                    "N.º de autorización",
                                    // Puede ser "No informado" si aún está pendiente.
                                    MostrarTexto(
                                        autorizacion
                                            .NumeroAutorizacion)));
                    });
            });
        }

        // Construye el cuerpo principal del ticket, dividido en secciones lógicas.
        // Cada sección es un bloque con fondo azul claro en el título y contenido interno.
        // Las secciones se apilan verticalmente con 12 puntos de separación.
        private static void CrearContenido(
            IContainer container,
            AutorizacionDto autorizacion)
        {
            container.Column(column =>
            {
                column.Spacing(12);

                // Sección 1: Datos del afiliado (número de carnet y nombre completo).
                column.Item()
                    .Element(c =>
                        CrearSeccionAfiliado(
                            c,
                            autorizacion));

                // Sección 2: Prestador e institución (médico y clínica donde se realizará).
                column.Item()
                    .Element(c =>
                        CrearSeccionPrestador(
                            c,
                            autorizacion));

                // Sección 3: Prestación y diagnóstico (qué se hace y por qué, con CIE-10).
                column.Item()
                    .Element(c =>
                        CrearSeccionPrestacion(
                            c,
                            autorizacion));

                // Sección 4: Plan, cobertura e importes (coseguros del afiliado y obra social).
                column.Item()
                    .Element(c =>
                        CrearSeccionCobertura(
                            c,
                            autorizacion));

                // Sección 5: Fechas y vigencia (cuándo vence la autorización).
                column.Item()
                    .Element(c =>
                        CrearSeccionFechas(
                            c,
                            autorizacion));

                // Aviso de urgencia: se muestra solo si la solicitud fue marcada urgente.
                // Fondo naranja llamativo para que sea inmediatamente visible.
                if (autorizacion.EsUrgente)
                {
                    column.Item()
                        .Background(
                            Colors.Orange.Lighten4)
                        .Border(1)
                        .BorderColor(
                            Colors.Orange.Darken1)
                        .Padding(10)
                        .Text(
                            "ATENCIÓN: Solicitud marcada como urgente.")
                        .Bold()
                        .FontColor(
                            Colors.Orange.Darken4);
                }

                // Sección 6 (condicional): Observaciones del auditor, del solicitante
                // y/u otras observaciones. Se muestra solo si alguno de estos campos tiene texto.
                if (!string.IsNullOrWhiteSpace(
                        autorizacion.DetalleSolicitud) ||
                    !string.IsNullOrWhiteSpace(
                        autorizacion.ObservacionAuditor) ||
                    !string.IsNullOrWhiteSpace(
                        autorizacion.Observaciones))
                {
                    column.Item()
                        .Element(c =>
                            CrearSeccionObservaciones(
                                c,
                                autorizacion));
                }

                // Aviso de documentación complementaria: cuadro gris con instrucciones
                // sobre cómo enviar estudios o análisis por mail.
                column.Item()
                    .PaddingTop(5)
                    .Background(
                        Colors.Grey.Lighten4)
                    .Border(1)
                    .BorderColor(
                        Colors.Grey.Lighten2)
                    .Padding(10)
                    .Column(aviso =>
                    {
                        aviso.Spacing(4);

                        aviso.Item()
                            .Text(
                                "Documentación complementaria")
                            .Bold();

                        aviso.Item()
                            .Text(
                                "En caso de contar con resultados de análisis, " +
                                "informes, estudios, imágenes u otra documentación, " +
                                "deberá enviarla a " +
                                "autorizaciones_prestadores@medtec.com, " +
                                "indicando el número de solicitud o autorización " +
                                "en el asunto.");
                    });

                // Leyenda de estado: texto explicativo en cursiva al pie del contenido.
                // Depende del estado de la autorización (Autorizada, Rechazada, etc.)
                // y de si está vencida.
                column.Item()
                    .PaddingTop(5)
                    .Text(
                        ObtenerLeyendaEstado(
                            autorizacion))
                    .Italic()
                    .FontSize(9)
                    .FontColor(
                        Colors.Grey.Darken2);
            });
        }

        // Sección "Datos del afiliado": número de carnet y nombre completo.
        // Usa la función genérica Seccion() que agrega el marco con título azul.
        private static void CrearSeccionAfiliado(
            IContainer container,
            AutorizacionDto autorizacion)
        {
            Seccion(
                container,
                "Datos del afiliado",
                contenido =>
                {
                    // Una fila con dos campos: número (1 unidad) y nombre (2 unidades = más ancho).
                    contenido.Row(row =>
                    {
                        row.RelativeItem()
                            .Element(c =>
                                Campo(
                                    c,
                                    "Número de afiliado",
                                    MostrarTexto(
                                        autorizacion
                                            .NumeroAfiliado)));

                        // RelativeItem(2): ocupa el doble de espacio que RelativeItem().
                        row.RelativeItem(2)
                            .Element(c =>
                                Campo(
                                    c,
                                    "Apellido y nombre",
                                    MostrarTexto(
                                        autorizacion
                                            .NombreAfiliado)));
                    });
                });
        }

        // Sección "Prestador e institución": dos filas.
        // Fila 1: código y nombre del médico/profesional.
        // Fila 2: código y nombre de la clínica/hospital donde se realizará.
        private static void CrearSeccionPrestador(
            IContainer container,
            AutorizacionDto autorizacion)
        {
            Seccion(
                container,
                "Prestador e institución",
                contenido =>
                {
                    contenido.Column(column =>
                    {
                        column.Spacing(8);

                        // Datos del prestador: código interno + nombre completo.
                        column.Item()
                            .Row(row =>
                            {
                                row.RelativeItem()
                                    .Element(c =>
                                        Campo(
                                            c,
                                            "Código del prestador",
                                            MostrarTexto(
                                                autorizacion
                                                    .CodigoPrestador)));

                                row.RelativeItem(2)
                                    .Element(c =>
                                        Campo(
                                            c,
                                            "Prestador",
                                            MostrarTexto(
                                                autorizacion
                                                    .NombrePrestador)));
                            });

                        // Datos de la institución: código interno + nombre de la clínica.
                        column.Item()
                            .Row(row =>
                            {
                                row.RelativeItem()
                                    .Element(c =>
                                        Campo(
                                            c,
                                            "Código institución",
                                            MostrarTexto(
                                                autorizacion
                                                    .CodigoInstitucion)));

                                row.RelativeItem(2)
                                    .Element(c =>
                                        Campo(
                                            c,
                                            "Institución",
                                            MostrarTexto(
                                                autorizacion
                                                    .NombreInstitucion)));
                            });
                    });
                });
        }

        // Sección "Prestación y diagnóstico": qué se va a hacer y por qué.
        // Fila 1: código de prestación + descripción + cantidad de sesiones.
        // Fila 2: código CIE-10 + descripción del diagnóstico.
        // Fila 3: modalidad de valoración (catálogo vs presupuesto).
        private static void CrearSeccionPrestacion(
            IContainer container,
            AutorizacionDto autorizacion)
        {
            Seccion(
                container,
                "Prestación y diagnóstico",
                contenido =>
                {
                    contenido.Column(column =>
                    {
                        column.Spacing(8);

                        // Primera fila: código (pequeño), descripción (grande), cantidad (fijo).
                        column.Item()
                            .Row(row =>
                            {
                                row.RelativeItem()
                                    .Element(c =>
                                        Campo(
                                            c,
                                            "Código prestación",
                                            MostrarTexto(
                                                autorizacion
                                                    .CodigoPrestacion)));

                                // RelativeItem(3): la descripción ocupa 3 veces el espacio del código.
                                row.RelativeItem(3)
                                    .Element(c =>
                                        Campo(
                                            c,
                                            "Prestación",
                                            MostrarTexto(
                                                autorizacion
                                                    .DescripcionPrestacion)));

                                // ConstantItem(75): ancho fijo para la columna "Cantidad".
                                row.ConstantItem(75)
                                    .Element(c =>
                                        Campo(
                                            c,
                                            "Cantidad",
                                            autorizacion
                                                .Cantidad
                                                .ToString()));
                            });

                        // Segunda fila: código CIE-10 + descripción del diagnóstico.
                        // El CIE-10 es la clasificación internacional de enfermedades;
                        // justifica médicamente por qué se necesita la prestación.
                        column.Item()
                            .Row(row =>
                            {
                                row.RelativeItem()
                                    .Element(c =>
                                        Campo(
                                            c,
                                            "Código CIE10",
                                            MostrarTexto(
                                                autorizacion
                                                    .CodigoCie10)));

                                row.RelativeItem(3)
                                    .Element(c =>
                                        Campo(
                                            c,
                                            "Diagnóstico",
                                            MostrarTexto(
                                                autorizacion
                                                    .DescripcionCie10)));
                            });

                        // Modalidad: define cómo se valorizó la prestación.
                        //   "Por presupuesto": el prestador envió un presupuesto ad-hoc.
                        //   "Valor de catálogo": se usa el precio del nomenclador de la obra social.
                        column.Item()
                            .Element(c =>
                                Campo(
                                    c,
                                    "Modalidad",
                                    autorizacion
                                        .EsPorPresupuesto
                                            ? "Por presupuesto"
                                            : "Valor de catálogo"));
                    });
                });
        }

        // Sección "Plan, cobertura e importes": información financiera de la autorización.
        // Fila 1: plan solicitado por el afiliado vs plan aplicado (puede diferir si cambió de plan).
        // Fila 2: cuatro importes en columnas iguales.
        //   - Valor prestación: precio base del nomenclador.
        //   - Presupuesto: importe del presupuesto del prestador (si es "Por presupuesto").
        //   - A cargo del afiliado: coseguro = ValorPrestacion * PorcentajeCoseguroAfiliado / 100.
        //   - A cargo de la obra social: el resto que paga la obra social.
        private static void CrearSeccionCobertura(
            IContainer container,
            AutorizacionDto autorizacion)
        {
            Seccion(
                container,
                "Plan, cobertura e importes",
                contenido =>
                {
                    contenido.Column(column =>
                    {
                        column.Spacing(8);

                        // Fila 1: plan solicitado vs plan final aplicado.
                        // Pueden diferir si el afiliado cambió de plan entre la solicitud y aprobación.
                        column.Item()
                            .Row(row =>
                            {
                                row.RelativeItem()
                                    .Element(c =>
                                        Campo(
                                            c,
                                            "Plan solicitado",
                                            CombinarCodigoNombre(
                                                autorizacion
                                                    .CodigoPlanSolicitado,
                                                autorizacion
                                                    .NombrePlanSolicitado)));

                                row.RelativeItem()
                                    .Element(c =>
                                        Campo(
                                            c,
                                            "Plan aplicado",
                                            CombinarCodigoNombre(
                                                autorizacion
                                                    .CodigoPlanFinal,
                                                autorizacion
                                                    .NombrePlanFinal)));
                            });

                        // Fila 2: los cuatro importes financieros con formato $ N.NNN.
                        // CampoImporte formatea decimal? a string con signo pesos.
                        column.Item()
                            .Row(row =>
                            {
                                // Precio base de catálogo de la prestación.
                                row.RelativeItem()
                                    .Element(c =>
                                        CampoImporte(
                                            c,
                                            "Valor prestación",
                                            autorizacion
                                                .ValorPrestacion));

                                // Importe del presupuesto enviado por el prestador.
                                row.RelativeItem()
                                    .Element(c =>
                                        CampoImporte(
                                            c,
                                            "Presupuesto",
                                            autorizacion
                                                .ImportePresupuesto));

                                // Coseguro del afiliado = lo que paga el paciente de su bolsillo.
                                // Calculado como porcentaje del Plan (PorcentajeCoseguroAfiliado).
                                row.RelativeItem()
                                    .Element(c =>
                                        CampoImporte(
                                            c,
                                            "A cargo del afiliado",
                                            autorizacion
                                                .CoseguroAfiliado));

                                // Coseguro de la obra social = lo que cubre la cobertura.
                                row.RelativeItem()
                                    .Element(c =>
                                        CampoImporte(
                                            c,
                                            "A cargo de la obra social",
                                            autorizacion
                                                .CoseguroObraSocial));
                            });
                    });
                });
        }

        // Sección "Fechas y vigencia": todas las fechas relevantes de la autorización.
        // Fila 1: fecha de solicitud | fecha de autorización | fecha de respuesta.
        // Fila 2: vencimiento de solicitud | vencimiento de autorización | vigencia (Vencida/Vigente).
        // La vigencia determina si el prestador puede usar la autorización hoy.
        private static void CrearSeccionFechas(
            IContainer container,
            AutorizacionDto autorizacion)
        {
            Seccion(
                container,
                "Fechas y vigencia",
                contenido =>
                {
                    contenido.Column(column =>
                    {
                        column.Spacing(8);

                        // Primera fila: las tres fechas del proceso de autorización.
                        column.Item()
                            .Row(row =>
                            {
                                // Cuando el afiliado o prestador creó la solicitud.
                                row.RelativeItem()
                                    .Element(c =>
                                        CampoFecha(
                                            c,
                                            "Solicitud",
                                            autorizacion
                                                .FechaSolicitud));

                                // Cuando el auditor aprobó (null si no fue autorizada aún).
                                row.RelativeItem()
                                    .Element(c =>
                                        CampoFecha(
                                            c,
                                            "Autorización",
                                            autorizacion
                                                .FechaAutorizacion));

                                // Cuando el auditor emitió cualquier respuesta (aprobó, rechazó, etc.).
                                row.RelativeItem()
                                    .Element(c =>
                                        CampoFecha(
                                            c,
                                            "Respuesta",
                                            autorizacion
                                                .FechaRespuesta));
                            });

                        // Segunda fila: fechas de vencimiento y estado de vigencia.
                        column.Item()
                            .Row(row =>
                            {
                                // Hasta cuándo el prestador puede usar la solicitud (aunque no esté autorizada).
                                row.RelativeItem()
                                    .Element(c =>
                                        CampoFecha(
                                            c,
                                            "Vencimiento de solicitud",
                                            autorizacion
                                                .FechaVencimientoSolicitud));

                                // Hasta cuándo la autorización aprobada es válida para realizarse.
                                row.RelativeItem()
                                    .Element(c =>
                                        CampoFecha(
                                            c,
                                            "Vencimiento de autorización",
                                            autorizacion
                                                .FechaVencimientoAutorizacion));

                                // EstaVencida: calculado en el DTO según la fecha actual vs vencimiento.
                                row.RelativeItem()
                                    .Element(c =>
                                        Campo(
                                            c,
                                            "Situación de vigencia",
                                            autorizacion
                                                .EstaVencida
                                                    ? "Vencida"
                                                    : "Vigente"));
                            });
                    });
                });
        }

        // Sección "Observaciones": campos de texto libre que enriquecen la autorización.
        // Cada uno se muestra solo si tiene contenido (no se generan cajas vacías).
        //   DetalleSolicitud: nota ingresada por quien solicita (afiliado o prestador).
        //   ObservacionAuditor: nota del auditor al aprobar/rechazar.
        //   Observaciones: campo genérico de texto adicional.
        private static void CrearSeccionObservaciones(
            IContainer container,
            AutorizacionDto autorizacion)
        {
            Seccion(
                container,
                "Observaciones",
                contenido =>
                {
                    contenido.Column(column =>
                    {
                        column.Spacing(7);

                        // Detalle de la solicitud: motivo o información adicional del solicitante.
                        if (!string.IsNullOrWhiteSpace(
                                autorizacion.DetalleSolicitud))
                        {
                            column.Item()
                                .Element(c =>
                                    Campo(
                                        c,
                                        "Detalle de la solicitud",
                                        autorizacion
                                            .DetalleSolicitud));
                        }

                        // Observación del auditor: justificación de la aprobación o rechazo.
                        if (!string.IsNullOrWhiteSpace(
                                autorizacion.ObservacionAuditor))
                        {
                            column.Item()
                                .Element(c =>
                                    Campo(
                                        c,
                                        "Observación del auditor",
                                        autorizacion
                                            .ObservacionAuditor));
                        }

                        // Otras observaciones: campo libre genérico.
                        if (!string.IsNullOrWhiteSpace(
                                autorizacion.Observaciones))
                        {
                            column.Item()
                                .Element(c =>
                                    Campo(
                                        c,
                                        "Otras observaciones",
                                        autorizacion
                                            .Observaciones));
                        }
                    });
                });
        }

        // Pie de página: aparece al final de cada página del PDF.
        // Izquierda: texto fijo "Comprobante generado por SSI".
        // Derecha: "Página X de Y" usando los contadores automáticos de QuestPDF.
        // CurrentPageNumber() y TotalPages() son calculados al renderizar, no en tiempo de código.
        private static void CrearPiePagina(
            IContainer container,
            AutorizacionDto autorizacion)
        {
            container
                .BorderTop(1)
                .BorderColor(
                    Colors.Grey.Lighten2)
                .PaddingTop(8)
                .Row(row =>
                {
                    // Columna izquierda: nombre del sistema que generó el comprobante.
                    row.RelativeItem()
                        .Text(
                            "Comprobante generado por SSI")
                        .FontSize(8)
                        .FontColor(
                            Colors.Grey.Darken1);

                    // Columna derecha: numeración dinámica de páginas.
                    // text.Span agrega fragmentos de texto concatenados.
                    // text.CurrentPageNumber() y text.TotalPages() son valores dinámicos
                    // que QuestPDF calcula al momento de generar el PDF.
                    row.RelativeItem()
                        .AlignRight()
                        .Text(text =>
                        {
                            text.DefaultTextStyle(
                                x => x
                                    .FontSize(8)
                                    .FontColor(
                                        Colors.Grey.Darken1));

                            text.Span("Página ");

                            text.CurrentPageNumber(); // Número de la página actual.

                            text.Span(" de ");

                            text.TotalPages(); // Total de páginas del documento.
                        });
                });
        }

        // Función auxiliar para crear una "sección" con título destacado.
        // Todas las secciones del ticket tienen el mismo diseño:
        //   - Marco con borde gris fino.
        //   - Encabezado con fondo azul muy claro y texto azul oscuro en negrita.
        //   - Área de contenido con padding interno.
        // Recibe una Action<IContainer> para que el llamador defina el contenido interno.
        // Esto evita repetir el código de estilo en cada sección (principio DRY).
        private static void Seccion(
            IContainer container,
            string titulo,
            Action<IContainer> contenido)
        {
            container
                .Border(1)
                .BorderColor(
                    Colors.Grey.Lighten2)
                .Column(column =>
                {
                    // Encabezado de sección: fondo azul claro, título en negrita azul oscuro.
                    column.Item()
                        .Background(
                            Colors.Blue.Lighten5)
                        .PaddingVertical(6)
                        .PaddingHorizontal(10)
                        .Text(titulo)
                        .Bold()
                        .FontColor(
                            Colors.Blue.Darken3);

                    // Área de contenido: se rellena con lo que define el llamador.
                    column.Item()
                        .Padding(10)
                        .Element(contenido);
                });
        }

        // Componente visual para un campo individual (etiqueta + valor).
        // La etiqueta se muestra pequeña y gris (8pt), el valor más grande y semi-negrita.
        // Patrón de diseño de formulario: "label sobre value".
        // Se usa en todas las secciones del ticket.
        private static void Campo(
            IContainer container,
            string etiqueta,
            string? valor)
        {
            container.Column(column =>
            {
                column.Spacing(2);

                // Etiqueta: texto descriptivo pequeño y gris (ej: "Número de afiliado").
                column.Item()
                    .Text(etiqueta)
                    .FontSize(8)
                    .FontColor(
                        Colors.Grey.Darken1);

                // Valor: el dato en sí, en semi-negrita. MostrarTexto convierte null en "No informado".
                column.Item()
                    .Text(MostrarTexto(valor))
                    .SemiBold();
            });
        }

        // Variante de Campo para valores monetarios (decimal?).
        // Convierte el decimal a string con formato "$ N.NNN" usando FormatearImporte.
        // Si el valor es null, muestra "No informado".
        private static void CampoImporte(
            IContainer container,
            string etiqueta,
            decimal? valor)
        {
            Campo(
                container,
                etiqueta,
                valor.HasValue
                    ? FormatearImporte(
                        valor.Value)
                    : "No informado");
        }

        // Variante de Campo para fechas (DateTime?).
        // Formatea la fecha como "dd/MM/yyyy HH:mm" (formato argentino con hora).
        // Si la fecha es null, muestra "No informada".
        private static void CampoFecha(
            IContainer container,
            string etiqueta,
            DateTime? fecha)
        {
            Campo(
                container,
                etiqueta,
                fecha.HasValue
                    ? fecha.Value.ToString(
                        "dd/MM/yyyy HH:mm")
                    : "No informada");
        }

        // Versión destacada del campo: caja con fondo gris y borde, texto más grande.
        // Se usa en el encabezado para mostrar N.º de solicitud y N.º de autorización
        // de forma prominente y fácilmente identificable.
        private static void CampoDestacado(
            IContainer container,
            string etiqueta,
            string valor)
        {
            container
                .PaddingHorizontal(5)
                .Background(
                    Colors.Grey.Lighten4)
                .Border(1)
                .BorderColor(
                    Colors.Grey.Lighten2)
                .Padding(8)
                .Column(column =>
                {
                    // Etiqueta chica y gris.
                    column.Item()
                        .Text(etiqueta)
                        .FontSize(8)
                        .FontColor(
                            Colors.Grey.Darken1);

                    // Valor grande y negrita: "AUT-2024-00045" (12pt, llamativo).
                    column.Item()
                        .Text(valor)
                        .Bold()
                        .FontSize(12);
                });
        }

        // Genera el texto de leyenda al pie del contenido según el estado de la autorización.
        // Proporciona una explicación legible del estado para el afiliado o prestador.
        // Usa switch expression de C# 8+ para manejar cada estado.
        private static string ObtenerLeyendaEstado(
            AutorizacionDto autorizacion)
        {
            // Si ya venció (independientemente del estado), se muestra un aviso de vencimiento.
            if (autorizacion.EstaVencida)
            {
                return
                    "Este comprobante corresponde a una autorización " +
                    "o solicitud vencida.";
            }

            // Para autorizaciones vigentes, la leyenda depende del estado actual.
            return autorizacion.Estado switch
            {
                // Autorizada: el prestador puede realizar la prestación antes del vencimiento.
                "Autorizada" =>
                    "La prestación se encuentra autorizada. " +
                    "Verifique la fecha de vencimiento antes de realizarla.",

                // Rechazada: no se puede realizar la prestación con esta autorización.
                "Rechazada" =>
                    "La solicitud fue rechazada. Consulte las observaciones " +
                    "incluidas en este comprobante.",

                // Anulada: fue invalidada después de aprobarse.
                "Anulada" =>
                    "La autorización fue anulada y no puede utilizarse.",

                // Pendiente: el auditor aún no respondió.
                "Pendiente" =>
                    "La solicitud se encuentra pendiente de evaluación.",

                // Pendiente de ampliación: el auditor pidió más documentación.
                "Pendiente de ampliación" =>
                    "Se requiere documentación o información adicional.",

                // Cualquier otro estado desconocido.
                _ =>
                    "Este comprobante refleja el estado de la autorización " +
                    "al momento de su emisión."
            };
        }

        // Helper: convierte un string nulo o vacío en "No informado" para el PDF.
        // Evita que aparezcan celdas vacías o celdas con "null" en el documento.
        private static string MostrarTexto(
            string? valor)
        {
            return string.IsNullOrWhiteSpace(valor)
                ? "No informado"
                : valor.Trim();
        }

        // Helper: combina código y nombre en un solo string legible.
        // Ej: "BASICO - Plan Básico" o solo "Plan Básico" si no hay código.
        // Se usa para los campos de Plan donde se quiere mostrar ambos datos juntos.
        private static string CombinarCodigoNombre(
            string? codigo,
            string? nombre)
        {
            // Ambos vacíos → "No informado"
            if (string.IsNullOrWhiteSpace(codigo) &&
                string.IsNullOrWhiteSpace(nombre))
            {
                return "No informado";
            }

            // Solo nombre → muestra solo el nombre.
            if (string.IsNullOrWhiteSpace(codigo))
            {
                return nombre!.Trim();
            }

            // Solo código → muestra solo el código.
            if (string.IsNullOrWhiteSpace(nombre))
            {
                return codigo.Trim();
            }

            // Ambos presentes → "CODIGO - Nombre"
            return $"{codigo.Trim()} - {nombre.Trim()}";
        }

        // Helper: formatea un importe decimal con símbolo de pesos y separador de miles.
        // Ej: 15000.00 → "$ 15.000"
        // N0: formato numérico con separador de miles, sin decimales.
        private static string FormatearImporte(
            decimal valor)
        {
            return $"$ {valor:N0}";
        }

        // Asigna un color al texto del estado en el encabezado del ticket.
        // Cada estado tiene un color semafórico para identificación visual rápida:
        //   Autorizada       → Verde   (positivo, se puede usar)
        //   Rechazada        → Rojo    (negativo, fue denegada)
        //   Anulada          → Gris    (inactiva, no válida)
        //   Pendiente ampli. → Naranja oscuro (requiere acción)
        //   En revisión      → Azul    (en proceso)
        //   Resto            → Naranja (pendiente normal)
        private static string ObtenerColorEstado(
            string? estado)
        {
            return estado switch
            {
                "Autorizada" =>
                    Colors.Green.Darken2,

                "Rechazada" =>
                    Colors.Red.Darken2,

                "Anulada" =>
                    Colors.Grey.Darken2,

                "Pendiente de ampliación" =>
                    Colors.Orange.Darken3,

                "En revisión" =>
                    Colors.Blue.Darken2,

                _ =>
                    Colors.Orange.Darken2
            };
        }

        // Limpia el nombre del archivo PDF eliminando los caracteres que el sistema operativo
        // no permite en nombres de archivo (/, \, :, *, ?, ", <, >, |).
        // Path.GetInvalidFileNameChars() devuelve el conjunto de caracteres inválidos
        // para la plataforma actual (Windows, Linux, macOS).
        // Si después de limpiar el resultado queda vacío (todo eran caracteres inválidos),
        // se usa "Autorizacion" como nombre de respaldo.
        private static string LimpiarNombreArchivo(
            string texto)
        {
            var caracteresInvalidos =
                Path.GetInvalidFileNameChars();

            // Se filtran del string original todos los caracteres que no son permitidos.
            var resultado =
                new string(
                    texto
                        .Where(
                            caracter =>
                                !caracteresInvalidos
                                    .Contains(caracter))
                        .ToArray());

            return string.IsNullOrWhiteSpace(resultado)
                ? "Autorizacion"
                : resultado;
        }
    }
}
