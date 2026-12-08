using Facturapro.Models.Entities;
using Facturapro.Models.Entities.Enums;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Facturapro.Services.Financieras
{
    public interface IPaqueteFinanciamientoPdfService
    {
        /// <summary>
        /// Genera el PDF del paquete de solicitud de financiamiento.
        /// Incluye: portada, datos del cliente, datos del vehículo, condiciones,
        /// check-list de documentos y resumen final.
        /// NO embebe las imágenes de los documentos (se descargan por separado).
        /// </summary>
        byte[] GenerarPaquete(
            SolicitudFinanciamiento solicitud,
            ConfiguracionEmpresa empresa,
            List<ClienteDocumento> documentosIncluidos);
    }

    public class PaqueteFinanciamientoPdfService : IPaqueteFinanciamientoPdfService
    {
        private const string COLOR_PRIMARIO = "#2563eb";
        private const string COLOR_SECUNDARIO = "#64748b";
        private const string COLOR_EXITO = "#16a34a";
        private const string COLOR_ALERTA = "#dc2626";

        public byte[] GenerarPaquete(
            SolicitudFinanciamiento solicitud,
            ConfiguracionEmpresa empresa,
            List<ClienteDocumento> documentosIncluidos)
        {
            var cultura = new System.Globalization.CultureInfo("es-DO");

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.Letter);
                    page.Margin(1.5f, Unit.Centimetre);
                    page.DefaultTextStyle(x => x.FontSize(10).FontFamily(Fonts.Arial));

                    page.Header().Element(h => ComposeHeader(h, empresa, solicitud));
                    page.Content().Element(c => ComposeContent(c, solicitud, documentosIncluidos, cultura));
                    page.Footer().Element(f => ComposeFooter(f, solicitud));
                });
            });

            return document.GeneratePdf();
        }

        private void ComposeHeader(IContainer container, ConfiguracionEmpresa empresa, SolicitudFinanciamiento solicitud)
        {
            container.Column(column =>
            {
                column.Item().Row(row =>
                {
                    row.RelativeItem().Column(col =>
                    {
                        col.Item().Text(empresa.NombreComercial ?? empresa.RazonSocialEmisor ?? "AutoDealer Pro")
                            .Bold().FontSize(16).FontColor(COLOR_PRIMARIO);
                        if (!string.IsNullOrEmpty(empresa.RNCEmisor))
                            col.Item().Text($"RNC: {empresa.RNCEmisor}").FontSize(9).FontColor(COLOR_SECUNDARIO);
                        if (!string.IsNullOrEmpty(empresa.TelefonoEmisor))
                            col.Item().Text($"Tel: {empresa.TelefonoEmisor}").FontSize(9).FontColor(COLOR_SECUNDARIO);
                    });
                    row.ConstantItem(180).AlignRight().Column(col =>
                    {
                        col.Item().AlignRight().Text("PAQUETE DE SOLICITUD")
                            .Bold().FontSize(13).FontColor(COLOR_PRIMARIO);
                        col.Item().AlignRight().Text("DE FINANCIAMIENTO")
                            .Bold().FontSize(13).FontColor(COLOR_PRIMARIO);
                        col.Item().PaddingTop(5).AlignRight().Text($"Solicitud #{solicitud.Id:D6}")
                            .Bold().FontSize(11);
                        col.Item().AlignRight().Text($"Fecha: {solicitud.FechaSolicitud:dd/MM/yyyy}")
                            .FontSize(9).FontColor(COLOR_SECUNDARIO);
                    });
                });

                column.Item().PaddingTop(8).LineHorizontal(2).LineColor(COLOR_PRIMARIO);
            });
        }

        private void ComposeContent(
            IContainer container,
            SolicitudFinanciamiento solicitud,
            List<ClienteDocumento> documentosIncluidos,
            System.Globalization.CultureInfo cultura)
        {
            container.PaddingVertical(10).Column(column =>
            {
                // ============ DESTINATARIO ============
                column.Item().Element(c => SectionTitle(c, "DIRIGIDO A", $"{solicitud.Financiera?.Nombre ?? "—"}"));
                column.Item().PaddingTop(5).Background(Colors.Grey.Lighten4).Padding(8).Column(c =>
                {
                    if (solicitud.Financiera != null)
                    {
                        c.Item().Text($"Atención: {solicitud.Financiera.Contacto ?? "Departamento de Créditos"}").FontSize(10);
                        if (!string.IsNullOrEmpty(solicitud.Financiera.Direccion))
                            c.Item().Text(solicitud.Financiera.Direccion).FontSize(9).FontColor(COLOR_SECUNDARIO);
                        if (!string.IsNullOrEmpty(solicitud.Financiera.TelefonoContacto))
                            c.Item().Text($"Tel: {solicitud.Financiera.TelefonoContacto}").FontSize(9).FontColor(COLOR_SECUNDARIO);
                        if (!string.IsNullOrEmpty(solicitud.Financiera.EmailContacto))
                            c.Item().Text($"Email: {solicitud.Financiera.EmailContacto}").FontSize(9).FontColor(COLOR_SECUNDARIO);
                    }
                });

                column.Item().PaddingTop(15);

                // ============ DATOS DEL CLIENTE ============
                column.Item().Element(c => SectionTitle(c, "DATOS DEL CLIENTE", ""));
                column.Item().PaddingTop(5).Element(c => ClienteData(c, solicitud));

                column.Item().PaddingTop(15);

                // ============ DATOS DEL VEHÍCULO ============
                column.Item().Element(c => SectionTitle(c, "DATOS DEL VEHÍCULO", ""));
                column.Item().PaddingTop(5).Element(c => VehiculoData(c, solicitud));

                column.Item().PaddingTop(15);

                // ============ CONDICIONES SOLICITADAS ============
                column.Item().Element(c => SectionTitle(c, "CONDICIONES SOLICITADAS", ""));
                column.Item().PaddingTop(5).Element(c => CondicionesData(c, solicitud, cultura));

                column.Item().PaddingTop(15);

                // ============ CHECKLIST DE DOCUMENTOS ============
                column.Item().Element(c => SectionTitle(c, "DOCUMENTOS ADJUNTOS", $"{documentosIncluidos.Count} documento(s)"));
                column.Item().PaddingTop(5).Element(c => ChecklistData(c, documentosIncluidos));

                if (!string.IsNullOrEmpty(solicitud.Observaciones))
                {
                    column.Item().PaddingTop(15);
                    column.Item().Element(c => SectionTitle(c, "OBSERVACIONES", ""));
                    column.Item().PaddingTop(5).Text(solicitud.Observaciones).FontSize(10);
                }
            });
        }

        private void SectionTitle(IContainer container, string titulo, string subtitulo)
        {
            container.Row(row =>
            {
                row.RelativeItem().Background(COLOR_PRIMARIO).Padding(5)
                    .Text(titulo).Bold().FontSize(11).FontColor(Colors.White);
                if (!string.IsNullOrEmpty(subtitulo))
                {
                    row.ConstantItem(120).Padding(5).AlignRight().Text(subtitulo).FontSize(9)
                        .FontColor(COLOR_SECUNDARIO);
                }
            });
        }

        private void ClienteData(IContainer container, SolicitudFinanciamiento solicitud)
        {
            var cli = solicitud.Cliente;
            if (cli == null) { container.Text("—"); return; }

            container.Table(table =>
            {
                table.ColumnsDefinition(cols =>
                {
                    cols.RelativeColumn(1);
                    cols.RelativeColumn(2);
                    cols.RelativeColumn(1);
                    cols.RelativeColumn(2);
                });

                Row(table, "Nombre completo:", cli.NombreCompleto, "RNC / Cédula:", cli.RNC ?? "—");
                Row(table, "Email:", cli.Email ?? "—", "Teléfono:", cli.Telefono ?? "—");
                Row(table, "Dirección:", cli.Direccion ?? "—", "Ciudad:", cli.Ciudad ?? "—");
                Row(table, "Tipo persona:", cli.TipoPersona.ToString(), "Estado civil:", cli.EstadoCivil?.ToString() ?? "—");
                Row(table, "Profesión / Oficio:", cli.ProfesionOficio ?? "—", "Nacionalidad:", cli.Nacionalidad ?? "—");
                if (cli.FechaNacimiento.HasValue)
                    Row(table, "Fecha de nacimiento:", cli.FechaNacimiento.Value.ToString("dd/MM/yyyy"), "Edad:", $"{cli.Edad} años");
            });
        }

        private void VehiculoData(IContainer container, SolicitudFinanciamiento solicitud)
        {
            var v = solicitud.Vehiculo;
            if (v == null) { container.Text("—"); return; }

            var cultura = new System.Globalization.CultureInfo("es-DO");

            container.Table(table =>
            {
                table.ColumnsDefinition(cols =>
                {
                    cols.RelativeColumn(1);
                    cols.RelativeColumn(2);
                    cols.RelativeColumn(1);
                    cols.RelativeColumn(2);
                });

                var marca = (v as dynamic).Marca?.Nombre ?? v.MarcaId.ToString();
                var modelo = (v as dynamic).Modelo?.Nombre ?? v.ModeloId.ToString();

                Row(table, "Marca / Modelo:", $"{marca} {modelo}", "Año:", v.Anio.ToString());
                Row(table, "VIN:", v.VIN, "Condición:", v.Condicion.ToString());
                Row(table, "Kilometraje:", $"{v.Kilometraje:N0} km", "Color:", v.ColorId?.ToString() ?? "—");
                Row(table, "Origen:", v.Origen.ToString(), "Estado:", v.Estado.ToString());
            });
        }

        private void CondicionesData(IContainer container, SolicitudFinanciamiento solicitud, System.Globalization.CultureInfo cultura)
        {
            container.Table(table =>
            {
                table.ColumnsDefinition(cols =>
                {
                    cols.RelativeColumn(1);
                    cols.RelativeColumn(2);
                    cols.RelativeColumn(1);
                    cols.RelativeColumn(2);
                });

                Row(table, "Monto solicitado:", solicitud.MontoSolicitado.ToString("C2", cultura),
                       "Plazo:", $"{solicitud.PlazoMeses} meses");
                Row(table, "Tasa propuesta:", solicitud.TasaPropuesta.HasValue ? $"{solicitud.TasaPropuesta:N2}% anual" : "—",
                       "Cuota referencia:", solicitud.CuotaMensual.HasValue ? solicitud.CuotaMensual.Value.ToString("C2", cultura) : "—");
                if (solicitud.Factura != null)
                {
                    Row(table, "Factura vinculada:", solicitud.Factura.NumeroFactura,
                           "Total factura:", solicitud.Factura.Total.ToString("C2", cultura));
                }
            });
        }

        private void ChecklistData(IContainer container, List<ClienteDocumento> documentos)
        {
            if (!documentos.Any())
            {
                container.Padding(8).Background(Colors.Orange.Lighten4)
                    .Text("⚠ No se adjuntaron documentos del cliente. La financiera no podrá evaluar la solicitud sin documentación.")
                    .FontSize(10).FontColor(COLOR_ALERTA);
                return;
            }

            container.Table(table =>
            {
                table.ColumnsDefinition(cols =>
                {
                    cols.ConstantColumn(25);  // ✓
                    cols.RelativeColumn(3);   // Tipo
                    cols.RelativeColumn(2);   // Nombre archivo
                    cols.ConstantColumn(60);  // Estado
                    cols.ConstantColumn(60);  // Vence
                });

                table.Header(h =>
                {
                    h.Cell().Background(COLOR_SECUNDARIO).Padding(4).Text("✓").FontColor(Colors.White).Bold().FontSize(9);
                    h.Cell().Background(COLOR_SECUNDARIO).Padding(4).Text("TIPO DE DOCUMENTO").FontColor(Colors.White).Bold().FontSize(9);
                    h.Cell().Background(COLOR_SECUNDARIO).Padding(4).Text("ARCHIVO").FontColor(Colors.White).Bold().FontSize(9);
                    h.Cell().Background(COLOR_SECUNDARIO).Padding(4).Text("ESTADO").FontColor(Colors.White).Bold().FontSize(9);
                    h.Cell().Background(COLOR_SECUNDARIO).Padding(4).Text("VENCE").FontColor(Colors.White).Bold().FontSize(9);
                });

                int rowNum = 0;
                foreach (var doc in documentos)
                {
                    var bg = rowNum % 2 == 0 ? Colors.White : Colors.Grey.Lighten4;
                    table.Cell().Background(bg).Padding(4).Text("☑").FontColor(COLOR_EXITO).FontSize(11);
                    table.Cell().Background(bg).Padding(4).Text(GetEnumDisplayName(doc.TipoDocumento)).FontSize(9);
                    table.Cell().Background(bg).Padding(4).Text(doc.NombreArchivo).FontSize(8).FontColor(COLOR_SECUNDARIO);
                    table.Cell().Background(bg).Padding(4).Text(doc.Estado.ToString()).FontSize(9);
                    table.Cell().Background(bg).Padding(4).Text(doc.FechaVencimiento?.ToString("dd/MM/yyyy") ?? "—").FontSize(9);
                    rowNum++;
                }
            });
        }

        private void ComposeFooter(IContainer container, SolicitudFinanciamiento solicitud)
        {
            container.Column(col =>
            {
                col.Item().PaddingTop(15).LineHorizontal(1).LineColor(COLOR_SECUNDARIO);

                col.Item().PaddingTop(5).Row(row =>
                {
                    row.RelativeItem().Column(c =>
                    {
                        c.Item().Text("NOTA IMPORTANTE").Bold().FontSize(8).FontColor(COLOR_PRIMARIO);
                        c.Item().PaddingTop(2).Text(
                            "Este paquete contiene información confidencial del cliente. " +
                            "Los documentos originales se entregan por separado o pueden ser descargados " +
                            "desde el sistema del dealer. La evaluación crediticia está sujeta a las " +
                            "políticas de la financiera y a la verificación del buró de crédito.")
                            .FontSize(7).FontColor(COLOR_SECUNDARIO);
                    });
                });

                col.Item().PaddingTop(10).Row(row =>
                {
                    row.RelativeItem().Text($"Generado el {DateTime.Now:dd/MM/yyyy HH:mm}").FontSize(7).FontColor(COLOR_SECUNDARIO);
                    row.RelativeItem().AlignRight().Text($"Solicitud #{solicitud.Id:D6}").FontSize(7).FontColor(COLOR_SECUNDARIO);
                });
            });
        }

        private static void Row(QuestPDF.Fluent.TableDescriptor table, string label1, string value1, string label2, string value2)
        {
            table.Cell().Padding(3).Text(label1).FontSize(9).SemiBold().FontColor(COLOR_SECUNDARIO);
            table.Cell().Padding(3).Text(value1).FontSize(10);
            table.Cell().Padding(3).Text(label2).FontSize(9).SemiBold().FontColor(COLOR_SECUNDARIO);
            table.Cell().Padding(3).Text(value2).FontSize(10);
        }

        private static string GetEnumDisplayName(Enum value)
        {
            var member = value.GetType().GetMember(value.ToString());
            if (member.Length > 0)
            {
                var attr = member[0].GetCustomAttributes(typeof(System.ComponentModel.DataAnnotations.DisplayAttribute), false)
                    .FirstOrDefault() as System.ComponentModel.DataAnnotations.DisplayAttribute;
                if (attr?.Name != null) return attr.Name;
            }
            return value.ToString();
        }
    }
}
