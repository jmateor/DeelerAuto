using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Facturapro.Models.Entities;
using QRCoder;
using System.Drawing;
using System.Drawing.Imaging;

namespace Facturapro.Services.PDF
{
    /// <summary>
    /// Servicio para generar representaciones impresas (PDF) de facturas electrónicas
    /// </summary>
    public interface IPdfService
    {
        byte[] GenerarFacturaPDF(Factura factura, ConfiguracionEmpresa empresa);
        byte[] GenerarFacturaPDF(Factura factura, ConfiguracionEmpresa empresa, string? logoPath);

        // Cotizaciones
        byte[] GenerarCotizacionPDF(Cotizacion cotizacion, ConfiguracionEmpresa empresa);
        byte[] GenerarCotizacionPDF(Cotizacion cotizacion, ConfiguracionEmpresa empresa, string? logoPath);
    }

    public class PdfService : IPdfService
    {
        private const string COLOR_PRIMARIO = "#2563eb"; // Azul corporativo
        private const string COLOR_SECUNDARIO = "#64748b"; // Gris
        private const string COLOR_FONDO = "#f8fafc"; // Gris claro

        // WebRoot se inyecta para resolver rutas relativas a wwwroot
        private readonly string _webRootPath;

        public PdfService()
        {
            // Fallback si no se inyecta IWebHostEnvironment
            _webRootPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
        }

        public PdfService(IWebHostEnvironment env)
        {
            _webRootPath = env.WebRootPath;
        }

        /// <summary>
        /// Resuelve un logo path (absoluto o relativo a wwwroot) a bytes para QuestPDF.
        /// Devuelve null si el archivo no existe o no se puede leer.
        /// </summary>
        private byte[]? ResolveLogoBytes(string? logoPath)
        {
            if (string.IsNullOrEmpty(logoPath)) return null;

            try
            {
                // Si es ruta absoluta y existe, usar directamente
                if (Path.IsPathRooted(logoPath) && File.Exists(logoPath))
                {
                    return File.ReadAllBytes(logoPath);
                }

                // Si es relativa (empieza con /uploads/...), resolver contra wwwroot
                var relative = logoPath.TrimStart('/');
                var fullPath = Path.Combine(_webRootPath, relative.Replace('/', Path.DirectorySeparatorChar));
                if (File.Exists(fullPath))
                {
                    return File.ReadAllBytes(fullPath);
                }
            }
            catch
            {
                // Cualquier error → null (cae al fallback del nombre)
            }

            return null;
        }

        public byte[] GenerarFacturaPDF(Factura factura, ConfiguracionEmpresa empresa)
        {
            return GenerarFacturaPDF(factura, empresa, null);
        }

        public byte[] GenerarFacturaPDF(Factura factura, ConfiguracionEmpresa empresa, string? logoPath)
        {
            // Generar código QR con la información del comprobante
            var qrCode = GenerarQRCode(factura, empresa);

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    // Tamaño según TipoTicket configurado
                    page.Size(empresa.TipoTicket switch
                    {
                        "half" => PageSizes.A5,
                        "letter" => PageSizes.Letter,
                        _ => PageSizes.A4
                    });
                    page.Margin(2, Unit.Centimetre);
                    page.DefaultTextStyle(x => x.FontSize(10).FontFamily(Fonts.Verdana));

                    page.Header().Element(header => ComposeHeader(header, factura, empresa, logoPath));
                    page.Content().Element(content => ComposeContent(content, factura, empresa));
                    page.Footer().Element(footer => ComposeFooter(footer, factura, empresa, qrCode));
                });
            });

            return document.GeneratePdf();
        }

        private void ComposeHeader(IContainer container, Factura factura, ConfiguracionEmpresa empresa, string? logoPath)
        {
            container.Column(column =>
            {
                // Primera fila: Logo y datos de la empresa
                column.Item().Row(row =>
                {
                    // Logo o nombre de la empresa
                    row.RelativeItem().Column(col =>
                    {
                        // Decidir si mostrar logo: respeta MostrarLogo de la config y el logoPath resuelto
                        var logoToShow = empresa.MostrarLogo ? ResolveLogoBytes(logoPath) : null;

                        if (logoToShow != null && logoToShow.Length > 0)
                        {
                            try
                            {
                                col.Item().Height(60).Image(logoToShow).FitArea();
                            }
                            catch
                            {
                                // Si falla la carga del logo, mostrar nombre
                                col.Item().Text(empresa.NombreComercial ?? empresa.RazonSocialEmisor)
                                    .Bold().FontSize(18).FontColor(COLOR_PRIMARIO);
                            }
                        }
                        else if (empresa.MostrarLogo && !string.IsNullOrEmpty(empresa.LogoPath))
                        {
                            // Si MostrarLogo está activo pero el parámetro logoPath vino null,
                            // intentar resolver desde empresa.LogoPath (respaldo)
                            var fallback = ResolveLogoBytes(empresa.LogoPath);
                            if (fallback != null && fallback.Length > 0)
                            {
                                try
                                {
                                    col.Item().Height(60).Image(fallback).FitArea();
                                }
                                catch
                                {
                                    col.Item().Text(empresa.NombreComercial ?? empresa.RazonSocialEmisor)
                                        .Bold().FontSize(18).FontColor(COLOR_PRIMARIO);
                                }
                            }
                            else
                            {
                                col.Item().Text(empresa.NombreComercial ?? empresa.RazonSocialEmisor)
                                    .Bold().FontSize(18).FontColor(COLOR_PRIMARIO);
                            }
                        }
                        else
                        {
                            col.Item().Text(empresa.NombreComercial ?? empresa.RazonSocialEmisor)
                                .Bold().FontSize(18).FontColor(COLOR_PRIMARIO);
                        }

                        col.Item().Text(text =>
                        {
                            text.Span("RNC: ").SemiBold();
                            text.Span(empresa.RNCEmisor);
                        });

                        col.Item().Text(empresa.DireccionEmisor);

                        if (!string.IsNullOrEmpty(empresa.TelefonoEmisor))
                        {
                            col.Item().Text($"Tel: {empresa.TelefonoEmisor}");
                        }

                        if (!string.IsNullOrEmpty(empresa.CorreoEmisor))
                        {
                            col.Item().Text($"Email: {empresa.CorreoEmisor}");
                        }
                    });

                    // Tipo de comprobante y número
                    row.RelativeItem().AlignRight().Column(col =>
                    {
                        // Caja del tipo de comprobante
                        col.Item()
                            .Background(COLOR_PRIMARIO)
                            .Padding(10)
                            .AlignCenter()
                            .Text(factura.TipoECFTexto)
                            .Bold().FontSize(12).FontColor(Colors.White);

                        col.Item().Height(5);

                        // e-CF
                        if (!string.IsNullOrEmpty(factura.eNCF))
                        {
                            col.Item()
                                .Border(1)
                                .BorderColor(COLOR_PRIMARIO)
                                .Padding(8)
                                .Column(c =>
                                {
                                    c.Item().Text("e-CF (Número Electrónico)").FontSize(9).SemiBold();
                                    c.Item().Text(factura.eNCF).FontSize(11).Bold().FontColor(COLOR_PRIMARIO);
                                });
                        }
                        else
                        {
                            col.Item()
                                .Border(1)
                                .BorderColor(Colors.Red.Medium)
                                .Padding(8)
                                .AlignCenter()
                                .Text("FACTURA NO FIRMADA")
                                .FontSize(10).Bold().FontColor(Colors.Red.Medium);
                        }
                    });
                });

                column.Item().PaddingVertical(10).LineHorizontal(1).LineColor(COLOR_SECUNDARIO);
            });
        }

        private void ComposeContent(IContainer container, Factura factura, ConfiguracionEmpresa empresa)
        {
            container.Column(column =>
            {
                // Datos del cliente
                column.Item().Row(row =>
                {
                    row.RelativeItem().Column(col =>
                    {
                        col.Item().Text("FACTURAR A:").Bold().FontSize(11).FontColor(COLOR_PRIMARIO);
                        col.Item().Height(5);

                        col.Item().Text(factura.Cliente?.Nombre ?? "Consumidor Final").SemiBold();

                        if (!string.IsNullOrEmpty(factura.Cliente?.RNC))
                        {
                            col.Item().Text($"RNC: {factura.Cliente.RNC}");
                        }

                        if (!string.IsNullOrEmpty(factura.Cliente?.Direccion))
                        {
                            col.Item().Text(factura.Cliente.Direccion);
                        }

                        if (!string.IsNullOrEmpty(factura.Cliente?.Telefono))
                        {
                            col.Item().Text($"Tel: {factura.Cliente.Telefono}");
                        }
                    });

                    row.RelativeItem().AlignRight().Column(col =>
                    {
                        col.Item().Text("FECHA DE EMISIÓN:").Bold().FontSize(11).FontColor(COLOR_PRIMARIO);
                        col.Item().Height(5);

                        col.Item().Text(factura.FechaEmision.ToString("dd/MM/yyyy HH:mm"));

                        col.Item().Height(10);

                        col.Item().Text("Nº INTERNO:").Bold().FontSize(10).FontColor(COLOR_SECUNDARIO);
                        col.Item().Text(factura.NumeroFactura);

                        col.Item().Height(5);

                        col.Item().Text("VENCE:").Bold().FontSize(10).FontColor(COLOR_SECUNDARIO);
                        col.Item().Text(factura.FechaVencimiento.ToString("dd/MM/yyyy"));
                    });
                });

                // Bloque específico por tipo de comprobante extendido (E43/E45/E46/E47).
                // Solo se renderiza si el tipo coincide y los datos están poblados.
                RenderizarBloqueTipoExtendido(column, factura);

                column.Item().Height(15);

                // Tabla de líneas
                column.Item().Element(table => ComposeTable(table, factura, empresa));

                column.Item().Height(15);

                // Totales (respeta MostrarImpuestos)
                column.Item().AlignRight().Column(col =>
                {
                    col.Item().Width(250).Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(2);
                            columns.RelativeColumn(1);
                        });

                        // Subtotal
                        table.Cell().Text("Subtotal:").AlignRight().SemiBold();
                        table.Cell().Text($"$ {factura.Subtotal:N2}").AlignRight();

                        // ITBIS (solo si MostrarImpuestos está activo)
                        if (empresa.MostrarImpuestos)
                        {
                            table.Cell().Text($"ITBIS ({factura.PorcentajeITBIS}%):").AlignRight().SemiBold();
                            table.Cell().Text($"$ {factura.MontoITBIS:N2}").AlignRight();

                            // Línea separadora
                            table.Cell().ColumnSpan(2).PaddingVertical(5).LineHorizontal(1).LineColor(COLOR_SECUNDARIO);
                        }

                        // Total
                        table.Cell().Text("TOTAL:").AlignRight().Bold().FontSize(12).FontColor(COLOR_PRIMARIO);
                        table.Cell().Text($"$ {factura.Total:N2}").AlignRight().Bold().FontSize(12).FontColor(COLOR_PRIMARIO);
                    });
                });

                // Notas
                if (!string.IsNullOrEmpty(factura.Notas))
                {
                    column.Item().Height(20);
                    column.Item().Text("Notas:").SemiBold().FontSize(10);
                    column.Item().Text(factura.Notas).FontSize(9).FontColor(COLOR_SECUNDARIO);
                }

                // Estado DGII
                column.Item().Height(15);
                column.Item().Border(1)
                    .BorderColor(Colors.Grey.Lighten1)
                    .Background(Colors.Grey.Lighten3)
                    .Padding(8)
                    .Column(col =>
                    {
                        col.Item().Row(row =>
                        {
                            row.AutoItem().Text("Estado DGII:").SemiBold();

                            var (bgColor, textColor) = GetEstadoDGIColors(factura.EstadoDGII);
                            row.AutoItem().PaddingLeft(5)
                                .Background(bgColor)
                                .PaddingHorizontal(8)
                                .PaddingVertical(2)
                                .Text(factura.EstadoDGII ?? "Pendiente")
                                .FontColor(textColor).Bold().FontSize(9);
                        });

                        if (!string.IsNullOrEmpty(factura.MensajeDGII))
                        {
                            col.Item().Height(5);
                            col.Item().Text(factura.MensajeDGII).FontSize(9).FontColor(COLOR_SECUNDARIO);
                        }
                    });
            });
        }

        private void ComposeTable(IContainer container, Factura factura, ConfiguracionEmpresa empresa)
        {
            container.Table(table =>
            {
                // Definir columnas
                table.ColumnsDefinition(columns =>
                {
                    columns.ConstantColumn(40);   // #
                    columns.RelativeColumn(4);    // Descripción
                    columns.RelativeColumn(1.5f); // Cantidad
                    columns.RelativeColumn(2);    // Precio
                    columns.RelativeColumn(1.5f); // Desc
                    columns.RelativeColumn(2);    // Total
                });

                // Encabezados
                table.Header(header =>
                {
                    header.Cell().Background(COLOR_PRIMARIO).Padding(5).Text("#").FontColor(Colors.White).Bold();
                    header.Cell().Background(COLOR_PRIMARIO).Padding(5).Text("DESCRIPCIÓN").FontColor(Colors.White).Bold();
                    header.Cell().Background(COLOR_PRIMARIO).Padding(5).AlignCenter().Text("CANT.").FontColor(Colors.White).Bold();
                    header.Cell().Background(COLOR_PRIMARIO).Padding(5).AlignRight().Text("PRECIO").FontColor(Colors.White).Bold();
                    header.Cell().Background(COLOR_PRIMARIO).Padding(5).AlignRight().Text("DESC.").FontColor(Colors.White).Bold();
                    header.Cell().Background(COLOR_PRIMARIO).Padding(5).AlignRight().Text("TOTAL").FontColor(Colors.White).Bold();
                });

                // Filas de datos
                if (factura.Lineas != null)
                {
                    int rowNum = 0;
                    foreach (var linea in factura.Lineas.OrderBy(l => l.Orden))
                    {
                        var bgColor = rowNum % 2 == 0 ? Colors.White : Colors.Grey.Lighten3;

                        table.Cell().Background(bgColor).Padding(5).Text((rowNum + 1).ToString());
                        // Si MostrarDescripcion está activo, muestra el texto completo; si no, muestra solo "Item N"
                        var descText = empresa.MostrarDescripcion
                            ? (!string.IsNullOrEmpty(linea.Descripcion) ? linea.Descripcion : $"Item {rowNum + 1}")
                            : (linea.NombreItem ?? $"Item {rowNum + 1}");
                        table.Cell().Background(bgColor).Padding(5).Text(descText);
                        table.Cell().Background(bgColor).Padding(5).AlignCenter().Text(linea.Cantidad.ToString("N2"));
                        table.Cell().Background(bgColor).Padding(5).AlignRight().Text($"$ {linea.PrecioUnitario:N2}");
                        table.Cell().Background(bgColor).Padding(5).AlignRight().Text($"$ {linea.MontoDescuento:N2}");
                        table.Cell().Background(bgColor).Padding(5).AlignRight().Text($"$ {linea.MontoItem:N2}");

                        rowNum++;
                    }
                }
            });
        }

        private void ComposeFooter(IContainer container, Factura factura, ConfiguracionEmpresa empresa, byte[]? qrCode)
        {
            container.Column(column =>
            {
                // Línea separadora
                column.Item().LineHorizontal(1).LineColor(COLOR_SECUNDARIO);
                column.Item().Height(10);

                // Sección del QR y firmas (solo si MostrarCodigoBarras está activo)
                if (empresa.MostrarCodigoBarras)
                {
                    column.Item().Row(row =>
                    {
                        // QR Code
                        if (qrCode != null)
                        {
                            row.RelativeItem().Row(innerRow =>
                            {
                                innerRow.AutoItem().Width(80).Height(80).Image(qrCode);
                                innerRow.AutoItem().PaddingLeft(10).Column(col =>
                                {
                                    col.Item().Text("Escanea el código QR").SemiBold().FontSize(9);
                                    col.Item().Text("para verificar la").FontSize(8).FontColor(COLOR_SECUNDARIO);
                                    col.Item().Text("factura electrónica").FontSize(8).FontColor(COLOR_SECUNDARIO);
                                    col.Item().Height(5);
                                    col.Item().Text("Enlace de verificación:").SemiBold().FontSize(8);
                                    col.Item().Text(GenerarEnlaceVerificacion(factura)).FontSize(7).FontColor(COLOR_PRIMARIO);
                                });
                            });
                        }

                        // Firmas
                        row.RelativeItem().AlignRight().PaddingRight(20).Column(col =>
                        {
                            col.Item().Height(40).AlignBottom().AlignCenter()
                                .Width(150).LineHorizontal(1).LineColor(Colors.Black);
                            col.Item().AlignCenter().Text("Firma del Cliente").FontSize(9).SemiBold();
                        });
                    });
                }

                // Pie de página personalizado (respetando TamanoFuentePie)
                if (!string.IsNullOrEmpty(empresa.PiePagina))
                {
                    var fontSize = empresa.TamanoFuentePie switch
                    {
                        "small" => 9,
                        "large" => 13,
                        _ => 11
                    };

                    column.Item().Height(15);
                    column.Item().AlignCenter()
                        .Text(empresa.PiePagina)
                        .FontSize(fontSize)
                        .FontColor(COLOR_SECUNDARIO);
                }

                // Leyenda legal
                column.Item().Background(Colors.Grey.Lighten3).Padding(8).Column(col =>
                {
                    col.Item().Text("COMPROBANTE AUTORIZADO POR LA DGII").SemiBold().FontSize(9).AlignCenter();

                    col.Item().Height(5);

                    col.Item().AlignCenter().Text("Este comprobante fue generado en cumplimiento con el Reglamento 278-19 del Ministerio de Hacienda. Para verificar su autenticidad, visite https://www.dgii.gov.do")
                        .FontSize(8).FontColor(COLOR_SECUNDARIO);
                });
            });
        }

        private byte[]? GenerarQRCode(Factura factura, ConfiguracionEmpresa empresa)
        {
            try
            {
                // Crear el contenido del QR
                var qrContent = new
                {
                    RNC = empresa.RNCEmisor,
                    eNCF = factura.eNCF,
                    Fecha = factura.FechaEmision.ToString("dd/MM/yyyy"),
                    Total = factura.Total,
                    TrackId = factura.Id.ToString()
                };

                var qrText = $"https://ecf.dgii.gov.do/ConsultaTimbreCF/ConsultaTimbreCF.aspx?RncEmisor={empresa.RNCEmisor}&Ecf={factura.eNCF}";

                // Generar QR
                using var qrGenerator = new QRCodeGenerator();
                using var qrData = qrGenerator.CreateQrCode(qrText, QRCodeGenerator.ECCLevel.Q);
                using var qrCode = new PngByteQRCode(qrData);
                return qrCode.GetGraphic(20);
            }
            catch
            {
                return null;
            }
        }

        private string GenerarEnlaceVerificacion(Factura factura)
        {
            if (!string.IsNullOrEmpty(factura.eNCF) && !string.IsNullOrEmpty(factura.RNCEmisor))
            {
                return $"https://ecf.dgii.gov.do/ConsultaTimbreCF/ConsultaTimbreCF.aspx";
            }
            return "No disponible";
        }

        private (string bg, string text) GetEstadoDGIColors(string? estado)
        {
            return estado?.ToLower() switch
            {
                "aprobado" => (Colors.Green.Lighten3, Colors.Green.Darken2),
                "rechazado" => (Colors.Red.Lighten3, Colors.Red.Darken2),
                "enviado" => (Colors.Blue.Lighten3, Colors.Blue.Darken2),
                "firmado" => (Colors.Purple.Lighten3, Colors.Purple.Darken2),
                "enproceso" => (Colors.Orange.Lighten3, Colors.Orange.Darken2),
                _ => (Colors.Grey.Lighten3, Colors.Grey.Darken2)
            };
        }

        private string GetTipoECFTexto(string? tipoECF)
        {
            return tipoECF switch
            {
                "31" => "Crédito Fiscal",
                "32" => "Consumo",
                "33" => "Nota Débito",
                "34" => "Nota Crédito",
                "41" => "Compras",
                "43" => "Gastos Menores",
                "44" => "Régimen Especial",
                "45" => "Gubernamental",
                "46" => "Exportaciones",
                "47" => "Pagos al Exterior",
                _ => "Factura"
            };
        }

        /// <summary>
        /// Renderiza el bloque de información específica para tipos DGII
        /// extendidos (E43 Gastos Menores, E45 Gubernamental, E46 Exportaciones,
        /// E47 Pagos al Exterior). Solo emite el bloque si el tipo coincide y
        /// hay datos para mostrar.
        /// </summary>
        private void RenderizarBloqueTipoExtendido(ColumnDescriptor column, Factura factura)
        {
            switch (factura.TipoECF)
            {
                case "43":
                    if (string.IsNullOrEmpty(factura.ProveedorGastoMenorNombre)) return;
                    column.Item().PaddingVertical(8).Border(1).BorderColor(COLOR_SECUNDARIO).Padding(8).Column(c =>
                    {
                        c.Item().Text("DATOS DEL GASTO MENOR (E43)").Bold().FontSize(10).FontColor(COLOR_PRIMARIO);
                        c.Item().Height(3);
                        c.Item().Text($"Proveedor: {factura.ProveedorGastoMenorNombre}").FontSize(9);
                        if (!string.IsNullOrEmpty(factura.ProveedorGastoMenorDocumento))
                            c.Item().Text($"Documento: {factura.ProveedorGastoMenorDocumento}").FontSize(9);
                        if (factura.FechaGasto.HasValue)
                            c.Item().Text($"Fecha del gasto: {factura.FechaGasto:dd/MM/yyyy}").FontSize(9);
                    });
                    break;

                case "45":
                    if (string.IsNullOrEmpty(factura.InstitucionGubernamentalNombre)) return;
                    column.Item().PaddingVertical(8).Border(1).BorderColor(COLOR_SECUNDARIO).Padding(8).Column(c =>
                    {
                        c.Item().Text("INSTITUCIÓN GUBERNAMENTAL (E45)").Bold().FontSize(10).FontColor(COLOR_PRIMARIO);
                        c.Item().Height(3);
                        c.Item().Text($"Institución: {factura.InstitucionGubernamentalNombre}").FontSize(9);
                        if (!string.IsNullOrEmpty(factura.InstitucionGubernamentalRNC))
                            c.Item().Text($"RNC: {factura.InstitucionGubernamentalRNC}").FontSize(9);
                        if (!string.IsNullOrEmpty(factura.CodigoProveedorEstado))
                            c.Item().Text($"Código proveedor del Estado: {factura.CodigoProveedorEstado}").FontSize(9);
                        if (!string.IsNullOrEmpty(factura.NumeroOrdenCompra))
                            c.Item().Text($"Nº Orden de Compra: {factura.NumeroOrdenCompra}").FontSize(9);
                    });
                    break;

                case "46":
                    if (string.IsNullOrEmpty(factura.Incoterm) && string.IsNullOrEmpty(factura.PaisDestinoCodigo)) return;
                    column.Item().PaddingVertical(8).Border(1).BorderColor(COLOR_SECUNDARIO).Padding(8).Column(c =>
                    {
                        c.Item().Text("DATOS DE EXPORTACIÓN (E46)").Bold().FontSize(10).FontColor(COLOR_PRIMARIO);
                        c.Item().Height(3);
                        if (!string.IsNullOrEmpty(factura.Incoterm))
                            c.Item().Text($"INCOTERM: {factura.Incoterm}").FontSize(9);
                        if (!string.IsNullOrEmpty(factura.PaisDestinoCodigo))
                            c.Item().Text($"País destino: {factura.PaisDestinoCodigo}").FontSize(9);
                        if (!string.IsNullOrEmpty(factura.PuertoEmbarque))
                            c.Item().Text($"Puerto de embarque: {factura.PuertoEmbarque}").FontSize(9);
                        if (!string.IsNullOrEmpty(factura.PuertoDestino))
                            c.Item().Text($"Puerto de destino: {factura.PuertoDestino}").FontSize(9);
                        if (!string.IsNullOrEmpty(factura.NumeroDespacho))
                            c.Item().Text($"Nº Despacho: {factura.NumeroDespacho}").FontSize(9);
                        if (factura.FechaEmbarque.HasValue)
                            c.Item().Text($"Fecha de embarque: {factura.FechaEmbarque:dd/MM/yyyy}").FontSize(9);
                        if (!string.IsNullOrEmpty(factura.TipoExportacion))
                            c.Item().Text($"Tipo: {factura.TipoExportacion}").FontSize(9);
                    });
                    break;

                case "47":
                    if (string.IsNullOrEmpty(factura.ProveedorExtranjeroNombre)) return;
                    column.Item().PaddingVertical(8).Border(1).BorderColor(COLOR_SECUNDARIO).Padding(8).Column(c =>
                    {
                        c.Item().Text("PAGO AL EXTERIOR (E47)").Bold().FontSize(10).FontColor(COLOR_PRIMARIO);
                        c.Item().Height(3);
                        c.Item().Text($"Proveedor: {factura.ProveedorExtranjeroNombre}").FontSize(9);
                        if (!string.IsNullOrEmpty(factura.ProveedorExtranjeroTaxId))
                            c.Item().Text($"Tax ID: {factura.ProveedorExtranjeroTaxId}").FontSize(9);
                        if (!string.IsNullOrEmpty(factura.ProveedorExtranjeroPaisCodigo))
                            c.Item().Text($"País: {factura.ProveedorExtranjeroPaisCodigo}").FontSize(9);
                        if (!string.IsNullOrEmpty(factura.ProveedorExtranjeroDireccion))
                            c.Item().Text($"Dirección: {factura.ProveedorExtranjeroDireccion}").FontSize(9);
                        if (!string.IsNullOrEmpty(factura.TipoBienesServiciosAdquiridos))
                            c.Item().Text($"Tipo B/S: {factura.TipoBienesServiciosAdquiridos}").FontSize(9);
                        if (!string.IsNullOrEmpty(factura.ConceptoPagoExterior))
                            c.Item().Text($"Concepto: {factura.ConceptoPagoExterior}").FontSize(9);
                        if (factura.MontoISRRetenido > 0)
                            c.Item().Text($"ISR Retenido (27%): ${factura.MontoISRRetenido:N2}").Bold().FontSize(9);
                    });
                    break;
            }
        }

        /// <summary>
        /// Genera un reporte PDF con la lista de facturas
        /// </summary>
        public byte[] GenerarReportePDF(
            List<Factura> facturas,
            ConfiguracionEmpresa? empresa,
            DateTime fechaDesde,
            DateTime fechaHasta,
            string? tipoReporte)
        {
            var tituloReporte = tipoReporte switch
            {
                "anuladas" => "Reporte de Facturas Anuladas",
                "devoluciones" => "Reporte de Devoluciones",
                _ => "Reporte de Ventas"
            };

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(2, Unit.Centimetre);
                    page.DefaultTextStyle(x => x.FontSize(10).FontFamily(Fonts.Arial));

                    page.Header().Element(header => ComposeReportHeader(header, empresa, tituloReporte, fechaDesde, fechaHasta));
                    page.Content().Element(content => ComposeReportContent(content, facturas));
                    page.Footer().Element(footer => ComposeReportFooter(footer, fechaDesde, fechaHasta));
                });
            });

            return document.GeneratePdf();
        }

        private void ComposeReportHeader(IContainer container, ConfiguracionEmpresa? empresa, string titulo, DateTime desde, DateTime hasta)
        {
            container.Column(column =>
            {
                // Título de la empresa
                column.Item().Text(empresa?.NombreComercial ?? empresa?.RazonSocialEmisor ?? "Empresa")
                    .Bold().FontSize(16).FontColor(COLOR_PRIMARIO);

                if (!string.IsNullOrEmpty(empresa?.RNCEmisor))
                {
                    column.Item().Text($"RNC: {empresa.RNCEmisor}").FontSize(9);
                }

                column.Item().PaddingTop(10).LineHorizontal(1).LineColor(COLOR_SECUNDARIO);

                // Título del reporte y fechas
                column.Item().PaddingTop(10).Row(row =>
                {
                    row.RelativeItem().Text(titulo).Bold().FontSize(14).FontColor(COLOR_PRIMARIO);
                    row.RelativeItem().AlignRight().Text($"Período: {desde:dd/MM/yyyy} - {hasta:dd/MM/yyyy}")
                        .FontSize(10).FontColor(COLOR_SECUNDARIO);
                });

                column.Item().PaddingTop(5).LineHorizontal(1).LineColor(COLOR_SECUNDARIO);
            });
        }

        private void ComposeReportContent(IContainer container, List<Factura> facturas)
        {
            container.Column(column =>
            {
                column.Item().PaddingTop(10).Table(table =>
                {
                    // Definir columnas
                    table.ColumnsDefinition(columns =>
                    {
                        columns.ConstantColumn(80);   // Fecha
                        columns.RelativeColumn(2);    // Factura
                        columns.RelativeColumn(2.5f); // Cliente
                        columns.RelativeColumn(1.5f); // Tipo
                        columns.RelativeColumn(1.5f); // Estado
                        columns.RelativeColumn(1.5f); // Subtotal
                        columns.RelativeColumn(1.5f); // ITBIS
                        columns.RelativeColumn(1.5f); // Total
                    });

                    // Encabezados
                    table.Header(header =>
                    {
                        header.Cell().Background(COLOR_PRIMARIO).Padding(5).Text("FECHA").FontColor(Colors.White).Bold().FontSize(9);
                        header.Cell().Background(COLOR_PRIMARIO).Padding(5).Text("FACTURA").FontColor(Colors.White).Bold().FontSize(9);
                        header.Cell().Background(COLOR_PRIMARIO).Padding(5).Text("CLIENTE").FontColor(Colors.White).Bold().FontSize(9);
                        header.Cell().Background(COLOR_PRIMARIO).Padding(5).Text("TIPO").FontColor(Colors.White).Bold().FontSize(9);
                        header.Cell().Background(COLOR_PRIMARIO).Padding(5).Text("ESTADO").FontColor(Colors.White).Bold().FontSize(9);
                        header.Cell().Background(COLOR_PRIMARIO).Padding(5).AlignRight().Text("SUBTOTAL").FontColor(Colors.White).Bold().FontSize(9);
                        header.Cell().Background(COLOR_PRIMARIO).Padding(5).AlignRight().Text("ITBIS").FontColor(Colors.White).Bold().FontSize(9);
                        header.Cell().Background(COLOR_PRIMARIO).Padding(5).AlignRight().Text("TOTAL").FontColor(Colors.White).Bold().FontSize(9);
                    });

                    // Filas de datos
                    int rowNum = 0;
                    foreach (var factura in facturas.OrderBy(f => f.FechaEmision))
                    {
                        var bgColor = rowNum % 2 == 0 ? Colors.White : Colors.Grey.Lighten3;

                        table.Cell().Background(bgColor).Padding(5).Text(factura.FechaEmision.ToString("dd/MM/yyyy")).FontSize(9);
                        table.Cell().Background(bgColor).Padding(5).Text($"{factura.NumeroFactura}").FontSize(9);
                        table.Cell().Background(bgColor).Padding(5).Text(factura.Cliente?.Nombre ?? "Consumidor Final").FontSize(9);
                        table.Cell().Background(bgColor).Padding(5).Text(GetTipoECFTexto(factura.TipoECF)).FontSize(9);

                        // Estado con color
                        var estadoColor = factura.EstadoDGII?.ToLower() switch
                        {
                            "aprobado" or "firmado" => Colors.Green.Darken2,
                            "rechazado" => Colors.Red.Darken2,
                            "enviado" or "enproceso" => Colors.Orange.Darken2,
                            _ => Colors.Grey.Darken2
                        };
                        table.Cell().Background(bgColor).Padding(5).Text(factura.EstadoDGII ?? "Pendiente")
                            .FontColor(estadoColor).Bold().FontSize(9);

                        table.Cell().Background(bgColor).Padding(5).AlignRight().Text($"$ {factura.Subtotal:N2}").FontSize(9);
                        table.Cell().Background(bgColor).Padding(5).AlignRight().Text($"$ {factura.MontoITBIS:N2}").FontSize(9);
                        table.Cell().Background(bgColor).Padding(5).AlignRight().Text($"$ {factura.Total:N2}")
                            .Bold().FontColor(COLOR_PRIMARIO).FontSize(9);

                        rowNum++;
                    }
                });

                // Totales
                column.Item().PaddingTop(15).AlignRight().Column(totals =>
                {
                    totals.Item().Width(250).Table(table =>
                    {
                        table.ColumnsDefinition(cols =>
                        {
                            cols.RelativeColumn(2);
                            cols.RelativeColumn(1);
                        });

                        table.Cell().Text("Total Facturas:").AlignRight().Bold();
                        table.Cell().Text(facturas.Count.ToString()).AlignRight();

                        table.Cell().Text("Subtotal:").AlignRight().Bold();
                        table.Cell().Text($"$ {facturas.Sum(f => f.Subtotal):N2}").AlignRight();

                        table.Cell().Text("ITBIS:").AlignRight().Bold();
                        table.Cell().Text($"$ {facturas.Sum(f => f.MontoITBIS):N2}").AlignRight();

                        table.Cell().ColumnSpan(2).PaddingVertical(3).LineHorizontal(1).LineColor(COLOR_SECUNDARIO);

                        table.Cell().Text("TOTAL:").AlignRight().Bold().FontSize(12).FontColor(COLOR_PRIMARIO);
                        table.Cell().Text($"$ {facturas.Sum(f => f.Total):N2}").AlignRight().Bold().FontSize(12).FontColor(COLOR_PRIMARIO);
                    });
                });
            });
        }

        private void ComposeReportFooter(IContainer container, DateTime desde, DateTime hasta)
        {
            container.Column(column =>
            {
                column.Item().PaddingTop(20).LineHorizontal(1).LineColor(COLOR_SECUNDARIO);

                column.Item().PaddingTop(10).Row(row =>
                {
                    row.RelativeItem().Text($"Reporte generado el {DateTime.Now:dd/MM/yyyy HH:mm}").FontSize(8).FontColor(COLOR_SECUNDARIO);
                    row.RelativeItem().AlignRight().Text("Página 1 de 1").FontSize(8).FontColor(COLOR_SECUNDARIO);
                });
            });
        }

        #region Cotización

        public byte[] GenerarCotizacionPDF(Cotizacion cotizacion, ConfiguracionEmpresa empresa)
            => GenerarCotizacionPDF(cotizacion, empresa, null);

        public byte[] GenerarCotizacionPDF(Cotizacion cotizacion, ConfiguracionEmpresa empresa, string? logoPath)
        {
            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    // Cotizaciones: solo A4 (no hay versión térmica de un doc pre-venta)
                    page.Size(empresa.TipoTicket switch
                    {
                        "half" => PageSizes.A5,
                        "letter" => PageSizes.Letter,
                        _ => PageSizes.A4
                    });
                    page.Margin(2, Unit.Centimetre);
                    page.DefaultTextStyle(x => x.FontSize(10).FontFamily(Fonts.Verdana));

                    page.Header().Element(header => ComposeCotizacionHeader(header, cotizacion, empresa, logoPath));
                    page.Content().Element(content => ComposeCotizacionContent(content, cotizacion, empresa));
                    page.Footer().Element(footer => ComposeCotizacionFooter(footer, cotizacion, empresa));
                });
            });

            return document.GeneratePdf();
        }

        private void ComposeCotizacionHeader(IContainer container, Cotizacion cotizacion, ConfiguracionEmpresa empresa, string? logoPath)
        {
            container.Column(column =>
            {
                // Primera fila: Logo + datos empresa / caja "COTIZACIÓN"
                column.Item().Row(row =>
                {
                    // Logo + datos empresa (reutiliza el mismo patrón visual de la factura)
                    row.RelativeItem().Column(col =>
                    {
                        var logoToShow = empresa.MostrarLogo ? ResolveLogoBytes(logoPath) : null;

                        if (logoToShow != null && logoToShow.Length > 0)
                        {
                            try
                            {
                                col.Item().Height(60).Image(logoToShow).FitArea();
                            }
                            catch
                            {
                                col.Item().Text(empresa.NombreComercial ?? empresa.RazonSocialEmisor)
                                    .Bold().FontSize(18).FontColor(COLOR_PRIMARIO);
                            }
                        }
                        else if (empresa.MostrarLogo && !string.IsNullOrEmpty(empresa.LogoPath))
                        {
                            var fallback = ResolveLogoBytes(empresa.LogoPath);
                            if (fallback != null && fallback.Length > 0)
                            {
                                try { col.Item().Height(60).Image(fallback).FitArea(); }
                                catch
                                {
                                    col.Item().Text(empresa.NombreComercial ?? empresa.RazonSocialEmisor)
                                        .Bold().FontSize(18).FontColor(COLOR_PRIMARIO);
                                }
                            }
                            else
                            {
                                col.Item().Text(empresa.NombreComercial ?? empresa.RazonSocialEmisor)
                                    .Bold().FontSize(18).FontColor(COLOR_PRIMARIO);
                            }
                        }
                        else
                        {
                            col.Item().Text(empresa.NombreComercial ?? empresa.RazonSocialEmisor)
                                .Bold().FontSize(18).FontColor(COLOR_PRIMARIO);
                        }

                        col.Item().Text(text =>
                        {
                            text.Span("RNC: ").SemiBold();
                            text.Span(empresa.RNCEmisor);
                        });

                        col.Item().Text(empresa.DireccionEmisor);

                        if (!string.IsNullOrEmpty(empresa.TelefonoEmisor))
                            col.Item().Text($"Tel: {empresa.TelefonoEmisor}");

                        if (!string.IsNullOrEmpty(empresa.CorreoEmisor))
                            col.Item().Text($"Email: {empresa.CorreoEmisor}");
                    });

                    // Caja "COTIZACIÓN" + número (en lugar de Tipo ECF / e-CF)
                    row.RelativeItem().AlignRight().Column(col =>
                    {
                        col.Item()
                            .Background(COLOR_PRIMARIO)
                            .Padding(10)
                            .AlignCenter()
                            .Text("COTIZACIÓN")
                            .Bold().FontSize(14).FontColor(Colors.White);

                        col.Item().Height(5);

                        col.Item()
                            .Border(1)
                            .BorderColor(COLOR_PRIMARIO)
                            .Padding(8)
                            .Column(c =>
                            {
                                c.Item().Text("Nº Cotización").FontSize(9).SemiBold();
                                c.Item().Text(cotizacion.NumeroCotizacion).FontSize(12).Bold().FontColor(COLOR_PRIMARIO);
                            });
                    });
                });

                column.Item().PaddingVertical(10).LineHorizontal(1).LineColor(COLOR_SECUNDARIO);
            });
        }

        private void ComposeCotizacionContent(IContainer container, Cotizacion cotizacion, ConfiguracionEmpresa empresa)
        {
            var cultura = new System.Globalization.CultureInfo("es-DO");

            container.Column(column =>
            {
                // Datos del cliente + datos de la cotización
                column.Item().Row(row =>
                {
                    row.RelativeItem().Column(col =>
                    {
                        col.Item().Text("COTIZAR A:").Bold().FontSize(11).FontColor(COLOR_PRIMARIO);
                        col.Item().Height(5);

                        col.Item().Text(cotizacion.Cliente?.Nombre ?? "Consumidor Final").SemiBold();

                        if (!string.IsNullOrEmpty(cotizacion.Cliente?.RNC))
                            col.Item().Text($"RNC: {cotizacion.Cliente.RNC}");

                        if (!string.IsNullOrEmpty(cotizacion.Cliente?.Direccion))
                            col.Item().Text(cotizacion.Cliente.Direccion);

                        if (!string.IsNullOrEmpty(cotizacion.Cliente?.Telefono))
                            col.Item().Text($"Tel: {cotizacion.Cliente.Telefono}");

                        if (!string.IsNullOrEmpty(cotizacion.Cliente?.Email))
                            col.Item().Text($"Email: {cotizacion.Cliente.Email}");
                    });

                    row.RelativeItem().AlignRight().Column(col =>
                    {
                        col.Item().Text("FECHA DE EMISIÓN:").Bold().FontSize(11).FontColor(COLOR_PRIMARIO);
                        col.Item().Height(5);
                        col.Item().Text(cotizacion.FechaEmision.ToString("dd/MM/yyyy HH:mm"));

                        col.Item().Height(10);

                        col.Item().Text("VÁLIDA HASTA:").Bold().FontSize(10).FontColor(COLOR_SECUNDARIO);
                        col.Item().Text(cotizacion.FechaVencimiento.ToString("dd/MM/yyyy"));

                        col.Item().Height(5);

                        col.Item().Text("MONEDA:").Bold().FontSize(10).FontColor(COLOR_SECUNDARIO);
                        col.Item().Text(cotizacion.Moneda);
                    });
                });

                column.Item().Height(15);

                // Tabla de líneas (mismas columnas que la factura, con ITBIS 18% desde IndicadorITBIS)
                column.Item().Element(table => ComposeCotizacionTable(table, cotizacion, empresa));

                column.Item().Height(15);

                // Bloque "Tasa aplicada" (solo si la cotización está en USD y se capturó la tasa)
                if (cotizacion.Moneda == "USD" && cotizacion.TasaCambioFecha.HasValue)
                {
                    column.Item().Border(1)
                        .BorderColor(Colors.Blue.Lighten2)
                        .Background(Colors.Blue.Lighten4)
                        .Padding(8)
                        .Row(row =>
                        {
                            row.AutoItem().Text("Tasa de cambio aplicada:").SemiBold();
                            row.AutoItem().PaddingLeft(5).Text($"RD$ {cotizacion.TasaCambio:N4} por USD").Bold();
                            row.RelativeItem().AlignRight().Text(
                                $"(capturada {cotizacion.TasaCambioFecha.Value:dd/MM/yyyy HH:mm})")
                                .FontSize(9).FontColor(COLOR_SECUNDARIO).Italic();
                        });
                    column.Item().Height(10);
                }

                // Totales
                column.Item().AlignRight().Column(col =>
                {
                    col.Item().Width(280).Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(2);
                            columns.RelativeColumn(1);
                        });

                        table.Cell().Text("Subtotal:").AlignRight().SemiBold();
                        table.Cell().Text($"$ {cotizacion.Subtotal:N2}").AlignRight();

                        if (empresa.MostrarImpuestos && cotizacion.MontoITBIS > 0)
                        {
                            table.Cell().Text("ITBIS (18%):").AlignRight().SemiBold();
                            table.Cell().Text($"$ {cotizacion.MontoITBIS:N2}").AlignRight();
                            table.Cell().ColumnSpan(2).PaddingVertical(5).LineHorizontal(1).LineColor(COLOR_SECUNDARIO);
                        }

                        table.Cell().Text($"TOTAL ({cotizacion.Moneda}):").AlignRight().Bold().FontSize(12).FontColor(COLOR_PRIMARIO);
                        table.Cell().Text($"$ {cotizacion.Total:N2}").AlignRight().Bold().FontSize(12).FontColor(COLOR_PRIMARIO);

                        // Si está en USD, mostrar también el equivalente en DOP
                        if (cotizacion.Moneda == "USD" && cotizacion.TotalDOP > 0)
                        {
                            table.Cell().Text("Equivalente DOP:").AlignRight().FontSize(9).FontColor(COLOR_SECUNDARIO);
                            table.Cell().Text($"RD$ {cotizacion.TotalDOP:N2}").AlignRight().FontSize(9).FontColor(COLOR_SECUNDARIO);
                        }
                    });
                });

                // Notas / condiciones
                if (!string.IsNullOrEmpty(cotizacion.Notas))
                {
                    column.Item().Height(20);
                    column.Item().Text("Condiciones / Notas:").SemiBold().FontSize(10);
                    column.Item().Text(cotizacion.Notas).FontSize(9).FontColor(COLOR_SECUNDARIO);
                }
            });
        }

        private void ComposeCotizacionTable(IContainer container, Cotizacion cotizacion, ConfiguracionEmpresa empresa)
        {
            container.Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.ConstantColumn(40);    // #
                    columns.RelativeColumn(4);     // Descripción
                    columns.RelativeColumn(1.5f);  // Cantidad
                    columns.RelativeColumn(2);     // Precio
                    columns.RelativeColumn(1.5f);  // Desc
                    columns.RelativeColumn(2);     // Total
                });

                table.Header(header =>
                {
                    header.Cell().Background(COLOR_PRIMARIO).Padding(5).Text("#").FontColor(Colors.White).Bold();
                    header.Cell().Background(COLOR_PRIMARIO).Padding(5).Text("DESCRIPCIÓN").FontColor(Colors.White).Bold();
                    header.Cell().Background(COLOR_PRIMARIO).Padding(5).AlignCenter().Text("CANT.").FontColor(Colors.White).Bold();
                    header.Cell().Background(COLOR_PRIMARIO).Padding(5).AlignRight().Text("PRECIO").FontColor(Colors.White).Bold();
                    header.Cell().Background(COLOR_PRIMARIO).Padding(5).AlignRight().Text("DESC.").FontColor(Colors.White).Bold();
                    header.Cell().Background(COLOR_PRIMARIO).Padding(5).AlignRight().Text("TOTAL").FontColor(Colors.White).Bold();
                });

                if (cotizacion.Lineas != null)
                {
                    int rowNum = 0;
                    foreach (var linea in cotizacion.Lineas.OrderBy(l => l.Orden))
                    {
                        var bgColor = rowNum % 2 == 0 ? Colors.White : Colors.Grey.Lighten3;

                        table.Cell().Background(bgColor).Padding(5).Text((rowNum + 1).ToString());

                        var descText = empresa.MostrarDescripcion
                            ? (!string.IsNullOrEmpty(linea.Descripcion) ? linea.Descripcion : $"Item {rowNum + 1}")
                            : (linea.Producto?.Nombre ?? $"Item {rowNum + 1}");

                        table.Cell().Background(bgColor).Padding(5).Text(descText);
                        table.Cell().Background(bgColor).Padding(5).AlignCenter().Text(linea.Cantidad.ToString("N2"));
                        table.Cell().Background(bgColor).Padding(5).AlignRight().Text($"$ {linea.PrecioUnitario:N2}");
                        table.Cell().Background(bgColor).Padding(5).AlignRight().Text($"$ {linea.Descuento:N2}");
                        table.Cell().Background(bgColor).Padding(5).AlignRight().Text($"$ {linea.Subtotal:N2}").Bold();

                        rowNum++;
                    }
                }
            });
        }

        private void ComposeCotizacionFooter(IContainer container, Cotizacion cotizacion, ConfiguracionEmpresa empresa)
        {
            container.Column(column =>
            {
                column.Item().LineHorizontal(1).LineColor(COLOR_SECUNDARIO);
                column.Item().Height(10);

                // Bloque de firmas (siempre para cotizaciones; no depende de MostrarCodigoBarras)
                column.Item().Row(row =>
                {
                    row.RelativeItem().Column(col =>
                    {
                        col.Item().Height(40).AlignBottom().AlignCenter()
                            .Width(180).LineHorizontal(1).LineColor(Colors.Black);
                        col.Item().AlignCenter().Text("Firma del Cliente").FontSize(9).SemiBold();
                    });

                    row.RelativeItem().Column(col =>
                    {
                        col.Item().Height(40).AlignBottom().AlignCenter()
                            .Width(180).LineHorizontal(1).LineColor(Colors.Black);
                        col.Item().AlignCenter().Text("Firma del Vendedor").FontSize(9).SemiBold();
                    });
                });

                // Pie de página personalizado (respeta TamanoFuentePie)
                if (!string.IsNullOrEmpty(empresa.PiePagina))
                {
                    var fontSize = empresa.TamanoFuentePie switch
                    {
                        "small" => 9,
                        "large" => 13,
                        _ => 11
                    };

                    column.Item().Height(15);
                    column.Item().AlignCenter()
                        .Text(empresa.PiePagina)
                        .FontSize(fontSize)
                        .FontColor(COLOR_SECUNDARIO);
                }

                // Leyenda legal de cotización (NO es comprobante fiscal)
                column.Item().Background(Colors.Orange.Lighten4).Padding(8).Column(col =>
                {
                    col.Item().Text("ESTA COTIZACIÓN NO ES UN COMPROBANTE FISCAL")
                        .SemiBold().FontSize(9).AlignCenter().FontColor(Colors.Orange.Darken3);
                    col.Item().Height(3);
                    col.Item().AlignCenter().Text(
                        $"Válida hasta {cotizacion.FechaVencimiento:dd/MM/yyyy}. " +
                        "Precios sujetos a cambio sin previo aviso. " +
                        "Para convertir esta cotización en factura, contacte al departamento de ventas.")
                        .FontSize(8).FontColor(COLOR_SECUNDARIO);
                });
            });
        }

        #endregion

        #region Reportes Tabulares Genéricos

        /// <summary>
        /// Genera un reporte PDF tabular genérico
        /// </summary>
        public byte[] GenerarReporteTabularPDF(
            string titulo,
            string? subtitulo,
            ConfiguracionEmpresa? empresa,
            List<string> columnas,
            List<List<string>> filas,
            Dictionary<string, string>? totales = null)
        {
            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4.Landscape());
                    page.Margin(1.5f, Unit.Centimetre);
                    page.DefaultTextStyle(x => x.FontSize(9).FontFamily(Fonts.Arial));

                    page.Header().Element(header => ComposeTabularHeader(header, empresa, titulo, subtitulo));
                    page.Content().Element(content => ComposeTabularContent(content, columnas, filas, totales));
                    page.Footer().Element(footer => ComposeGenericFooter(footer));
                });
            });

            return document.GeneratePdf();
        }

        private void ComposeTabularHeader(IContainer container, ConfiguracionEmpresa? empresa, string titulo, string? subtitulo)
        {
            container.Column(column =>
            {
                column.Item().Text(empresa?.NombreComercial ?? empresa?.RazonSocialEmisor ?? "Empresa")
                    .Bold().FontSize(14).FontColor(COLOR_PRIMARIO);

                if (!string.IsNullOrEmpty(empresa?.RNCEmisor))
                    column.Item().Text($"RNC: {empresa.RNCEmisor}").FontSize(9);

                column.Item().PaddingTop(8).LineHorizontal(1).LineColor(COLOR_SECUNDARIO);

                column.Item().PaddingTop(8).Row(row =>
                {
                    row.RelativeItem().Text(titulo).Bold().FontSize(12).FontColor(COLOR_PRIMARIO);
                    if (!string.IsNullOrEmpty(subtitulo))
                        row.RelativeItem().AlignRight().Text(subtitulo).FontSize(10).FontColor(COLOR_SECUNDARIO);
                });

                column.Item().PaddingTop(4).LineHorizontal(1).LineColor(COLOR_SECUNDARIO);
            });
        }

        private void ComposeTabularContent(IContainer container, List<string> columnas, List<List<string>> filas, Dictionary<string, string>? totales)
        {
            container.Column(column =>
            {
                column.Item().PaddingTop(8).Table(table =>
                {
                    // Definir columnas dinámicamente
                    table.ColumnsDefinition(columns =>
                    {
                        foreach (var _ in columnas)
                            columns.RelativeColumn();
                    });

                    // Encabezados
                    table.Header(header =>
                    {
                        foreach (var col in columnas)
                        {
                            header.Cell().Background(COLOR_PRIMARIO).Padding(4).Text(col)
                                .FontColor(Colors.White).Bold().FontSize(9);
                        }
                    });

                    // Filas
                    int rowNum = 0;
                    foreach (var fila in filas)
                    {
                        var bgColor = rowNum % 2 == 0 ? Colors.White : Colors.Grey.Lighten3;
                        foreach (var celda in fila)
                        {
                            table.Cell().Background(bgColor).Padding(4).Text(celda).FontSize(9);
                        }
                        rowNum++;
                    }
                });

                // Totales
                if (totales != null && totales.Any())
                {
                    column.Item().PaddingTop(12).AlignRight().Column(totals =>
                    {
                        totals.Item().Width(300).Table(table =>
                        {
                            table.ColumnsDefinition(cols =>
                            {
                                cols.RelativeColumn(2);
                                cols.RelativeColumn(1);
                            });

                            foreach (var total in totales)
                            {
                                table.Cell().Text(total.Key).AlignRight().Bold().FontSize(9);
                                table.Cell().Text(total.Value).AlignRight().FontSize(9);
                            }
                        });
                    });
                }
            });
        }

        private void ComposeGenericFooter(IContainer container)
        {
            container.Column(column =>
            {
                column.Item().LineHorizontal(1).LineColor(COLOR_SECUNDARIO);
                column.Item().PaddingTop(5).Row(row =>
                {
                    row.RelativeItem().Text($"Generado el {DateTime.Now:dd/MM/yyyy HH:mm}").FontSize(8).FontColor(COLOR_SECUNDARIO);
                    row.RelativeItem().AlignRight().Text("Facturapro - Reportes").FontSize(8).FontColor(COLOR_SECUNDARIO);
                });
            });
        }

        #endregion
    }
}
