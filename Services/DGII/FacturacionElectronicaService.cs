using Facturapro.Models.Entities;
using System.Xml;
using System.Xml.Linq;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography.Xml;
using System.Text;

namespace Facturapro.Services.DGII
{
    /// <summary>
    /// Servicio para generación y firma de e-CF según normativa DGII República Dominicana
    /// </summary>
    public class FacturacionElectronicaService
    {
        private readonly ILogger<FacturacionElectronicaService> _logger;
        private readonly ConfiguracionEmpresa _config;

        public FacturacionElectronicaService(
            ILogger<FacturacionElectronicaService> logger,
            ConfiguracionEmpresa config)
        {
            _logger = logger;
            _config = config;
        }

        /// <summary>
        /// Genera el XML del e-CF en formato DGII
        /// </summary>
        public XDocument GenerarXMLECF(Factura factura, Cliente cliente)
        {
            if (factura.Lineas == null || !factura.Lineas.Any())
                throw new InvalidOperationException("La factura debe tener al menos una línea");

            if (string.IsNullOrEmpty(factura.eNCF))
                throw new InvalidOperationException("El número e-CF es requerido");

            // Crear el documento XML con encoding UTF-8
            var doc = new XDocument(
                new XDeclaration("1.0", "UTF-8", null)
            );

            // Elemento raíz ECF
            var ecf = new XElement("ECF");

            // Agregar namespace si es necesario
            // ecf.SetAttributeValue(XNamespace.Xmlns + "xsi", "http://www.w3.org/2001/XMLSchema-instance");

            // 1. ENCABEZADO
            var encabezado = GenerarEncabezado(factura, cliente);
            ecf.Add(encabezado);

            // 2. DETALLES DE ITEMS
            var detallesItems = GenerarDetallesItems(factura.Lineas);
            ecf.Add(detallesItems);

            // 3. SUBTOTALES (opcional pero recomendado)
            var subtotales = GenerarSubtotales(factura);
            if (subtotales != null)
                ecf.Add(subtotales);

            // 4. FECHA Y HORA DE FIRMA (se agrega después de la firma)
            // var fechaHoraFirma = new XElement("FechaHoraFirma", DateTime.Now.ToString("dd-MM-yyyy HH:mm:ss"));
            // ecf.Add(fechaHoraFirma);

            XNamespace dgiiNs = "http://dgii.gov.do/empresa/facturaElectronica";
            AsignarNamespace(ecf, dgiiNs);

            doc.Add(ecf);
            return doc;
        }

        private void AsignarNamespace(XElement elemento, XNamespace ns)
        {
            elemento.Name = ns + elemento.Name.LocalName;
            foreach (var hijo in elemento.Elements())
            {
                AsignarNamespace(hijo, ns);
            }
        }

        /// <summary>
        /// Genera la sección Encabezado del XML
        /// </summary>
        private XElement GenerarEncabezado(Factura factura, Cliente cliente)
        {
            var encabezado = new XElement("Encabezado");

            // Versión del XML
            encabezado.Add(new XElement("Version", factura.VersionXML ?? "1.0"));

            // IdDoc - Información del Documento
            var idDoc = new XElement("IdDoc");
            idDoc.Add(new XElement("TipoeCF", factura.TipoECF ?? "31"));
            idDoc.Add(new XElement("eNCF", factura.eNCF));
            idDoc.Add(new XElement("FechaVencimientoSecuencia",
                factura.FechaVencimiento.ToString("dd-MM-yyyy")));
            idDoc.Add(new XElement("TipoIngresos", factura.TipoIngresos ?? "01"));
            idDoc.Add(new XElement("TipoPago", factura.TipoPago.ToString()));

            // TablaFormasPago — un nodo <FormaPago> por cada método con su monto real.
            // Tipos DGII: 1=Efectivo, 2=Cheque/Transferencia/Depósito, 3=Tarjeta
            // Crédito/Débito, 4=Crédito (a plazo), 5=Bonos/Vales, 6=Permuta,
            // 7=Nota de Crédito, 8=Otros.
            //
            // Para TipoPago=1 (Contado) emitimos un nodo por cada MontoXxx>0.
            // Para TipoPago=2 (Crédito) emitimos un único nodo con TipoPago=4
            // y MontoPago=0 (DGII espera la referencia de plazo en otra sección).
            // Para TipoPago=3 (Gratuito) no se emite TablaFormasPago.
            if (factura.TipoPago == 1) // Contado — desglose por método
            {
                var tablaFormasPago = new XElement("TablaFormasPago");
                bool hayAlgunaForma = false;

                if (factura.MontoEfectivo > 0)
                {
                    tablaFormasPago.Add(CrearFormaPago("1", factura.MontoEfectivo));
                    hayAlgunaForma = true;
                }
                if (factura.MontoCheque > 0)
                {
                    tablaFormasPago.Add(CrearFormaPago("2", factura.MontoCheque));
                    hayAlgunaForma = true;
                }
                if (factura.MontoTransferencia > 0)
                {
                    tablaFormasPago.Add(CrearFormaPago("2", factura.MontoTransferencia));
                    hayAlgunaForma = true;
                }
                if (factura.MontoTarjeta > 0)
                {
                    tablaFormasPago.Add(CrearFormaPago("3", factura.MontoTarjeta));
                    hayAlgunaForma = true;
                }

                // Fallback: si la factura es al contado pero no hay MontoXxx
                // desglosado, emitimos un único nodo de efectivo por el total.
                // Compat con facturas existentes que solo setean Total.
                if (!hayAlgunaForma)
                {
                    tablaFormasPago.Add(CrearFormaPago("1", factura.Total));
                }

                idDoc.Add(tablaFormasPago);
            }
            else if (factura.TipoPago == 2) // Crédito
            {
                var tablaFormasPago = new XElement("TablaFormasPago");
                tablaFormasPago.Add(CrearFormaPago("4", 0m));
                idDoc.Add(tablaFormasPago);
            }

            encabezado.Add(idDoc);

            // Emisor
            var emisor = new XElement("Emisor");
            emisor.Add(new XElement("RNCEmisor", _config.RNCEmisor));
            emisor.Add(new XElement("RazonSocialEmisor", _config.RazonSocialEmisor));
            emisor.Add(new XElement("DireccionEmisor", _config.DireccionEmisor));
            emisor.Add(new XElement("FechaEmision", factura.FechaEmision.ToString("dd-MM-yyyy")));

            if (!string.IsNullOrEmpty(_config.Municipio))
                emisor.Add(new XElement("Municipio", _config.Municipio));

            if (!string.IsNullOrEmpty(_config.Provincia))
                emisor.Add(new XElement("Provincia", _config.Provincia));

            encabezado.Add(emisor);

            // Comprador
            var comprador = new XElement("Comprador");
            comprador.Add(new XElement("RNCComprador", cliente.RNC ?? "000000000"));
            comprador.Add(new XElement("RazonSocialComprador", cliente.Nombre));

            if (!string.IsNullOrEmpty(cliente.Direccion))
                comprador.Add(new XElement("DireccionComprador", cliente.Direccion));

            encabezado.Add(comprador);

            // Totales
            var totales = new XElement("Totales");
            totales.Add(new XElement("MontoGravadoTotal", FormatearDecimal(factura.Subtotal)));
            totales.Add(new XElement("MontoGravadoI1", FormatearDecimal(factura.Subtotal)));
            totales.Add(new XElement("MontoExento", "0.00"));
            totales.Add(new XElement("ITBIS1", FormatearDecimal(factura.TotalITBIS)));
            totales.Add(new XElement("TotalITBIS", FormatearDecimal(factura.TotalITBIS)));
            totales.Add(new XElement("MontoTotal", FormatearDecimal(factura.Total)));
            totales.Add(new XElement("MontoNoFacturable", "0.00"));

            encabezado.Add(totales);

            // Información Referencia (Obligatorio para Notas de Crédito E34 y Débito E33)
            if ((factura.TipoECF == "33" || factura.TipoECF == "34") && !string.IsNullOrEmpty(factura.NCFModificado))
            {
                var informacionReferencia = new XElement("InformacionReferencia");
                informacionReferencia.Add(new XElement("NCFModificado", factura.NCFModificado));
                // Fecha del comprobante original que se modifica (spec DGII v1.0).
                // Si la factura original está disponible en BD, el caller la pasa
                // vía factura.FechaModificacion. Si no, no se emite el campo.
                if (factura.FechaModificacion.HasValue)
                {
                    informacionReferencia.Add(new XElement("FechaNCFModificado",
                        factura.FechaModificacion.Value.ToString("dd-MM-yyyy")));
                }
                // Código de modificación parametrizable (1-5 según motivo DGII).
                // 1=Anulación, 2=Corrección info, 3=Corrección monto, 4=Devolución, 5=Otros.
                // Default "1" = Anulación (compatible con NC existentes).
                informacionReferencia.Add(new XElement("CodigoModificacion", factura.CodigoModificacion ?? "1"));
                encabezado.Add(informacionReferencia);
            }

            // === Secciones específicas por tipo de comprobante (DGII v1.0) ===
            // Cada tipo tiene su sub-sección con los campos extendidos. Solo se
            // emiten si el tipo coincide y los campos están poblados; si no, la
            // DGII no exige la sección.
            switch (factura.TipoECF)
            {
                case "43": // Gastos Menores
                    GenerarEncabezadoE43(encabezado, factura);
                    break;

                case "45": // Gubernamental
                    GenerarEncabezadoE45(encabezado, factura);
                    break;

                case "46": // Exportaciones
                    GenerarEncabezadoE46(encabezado, factura);
                    break;

                case "47": // Pagos al Exterior
                    GenerarEncabezadoE47(encabezado, factura);
                    break;
            }

            return encabezado;
        }

        /// <summary>
        /// Sección <c>&lt;DatosGastosMenores&gt;</c> para E43: identifica al
        /// proveedor del gasto menor, la fecha del mismo y la categoría.
        /// DGII requiere proveedor identificado (RNC/Cédula) + fecha del gasto.
        /// </summary>
        private static void GenerarEncabezadoE43(XElement encabezado, Factura factura)
        {
            if (string.IsNullOrEmpty(factura.ProveedorGastoMenorNombre)
                && string.IsNullOrEmpty(factura.ProveedorGastoMenorDocumento))
            {
                return; // sin datos, omitir sección
            }

            var gastosMenores = new XElement("DatosGastosMenores");
            if (!string.IsNullOrEmpty(factura.ProveedorGastoMenorNombre))
                gastosMenores.Add(new XElement("NombreProveedor", factura.ProveedorGastoMenorNombre));
            if (!string.IsNullOrEmpty(factura.ProveedorGastoMenorDocumento))
                gastosMenores.Add(new XElement("DocumentoProveedor", factura.ProveedorGastoMenorDocumento));
            if (factura.FechaGasto.HasValue)
                gastosMenores.Add(new XElement("FechaGasto", factura.FechaGasto.Value.ToString("dd-MM-yyyy")));

            encabezado.Add(gastosMenores);
        }

        /// <summary>
        /// Sección <c>&lt;DatosInstitucionGubernamental&gt;</c> para E45:
        /// nombre y RNC de la institución, código de proveedor del Estado y
        /// número de orden de compra asociada.
        /// </summary>
        private static void GenerarEncabezadoE45(XElement encabezado, Factura factura)
        {
            if (string.IsNullOrEmpty(factura.InstitucionGubernamentalNombre)
                && string.IsNullOrEmpty(factura.InstitucionGubernamentalRNC))
            {
                return;
            }

            var instGob = new XElement("DatosInstitucionGubernamental");
            if (!string.IsNullOrEmpty(factura.InstitucionGubernamentalNombre))
                instGob.Add(new XElement("NombreInstitucion", factura.InstitucionGubernamentalNombre));
            if (!string.IsNullOrEmpty(factura.InstitucionGubernamentalRNC))
                instGob.Add(new XElement("RNCInstitucion", factura.InstitucionGubernamentalRNC));
            if (!string.IsNullOrEmpty(factura.CodigoProveedorEstado))
                instGob.Add(new XElement("CodigoProveedorEstado", factura.CodigoProveedorEstado));
            if (!string.IsNullOrEmpty(factura.NumeroOrdenCompra))
                instGob.Add(new XElement("NumeroOrdenCompra", factura.NumeroOrdenCompra));

            encabezado.Add(instGob);
        }

        /// <summary>
        /// Sección <c>&lt;DatosExportacion&gt;</c> para E46: INCOTERM, país
        /// destino (ISO), puertos de embarque/destino, número de despacho y
        /// fecha de embarque. TipoExportacion diferencia Bienes vs Servicios.
        /// </summary>
        private static void GenerarEncabezadoE46(XElement encabezado, Factura factura)
        {
            if (string.IsNullOrEmpty(factura.Incoterm)
                && string.IsNullOrEmpty(factura.PaisDestinoCodigo))
            {
                return;
            }

            var exportacion = new XElement("DatosExportacion");
            if (!string.IsNullOrEmpty(factura.Incoterm))
                exportacion.Add(new XElement("INCOTERM", factura.Incoterm));
            if (!string.IsNullOrEmpty(factura.PaisDestinoCodigo))
                exportacion.Add(new XElement("PaisDestino", factura.PaisDestinoCodigo));
            if (!string.IsNullOrEmpty(factura.PuertoEmbarque))
                exportacion.Add(new XElement("PuertoEmbarque", factura.PuertoEmbarque));
            if (!string.IsNullOrEmpty(factura.PuertoDestino))
                exportacion.Add(new XElement("PuertoDestino", factura.PuertoDestino));
            if (!string.IsNullOrEmpty(factura.NumeroDespacho))
                exportacion.Add(new XElement("NumeroDespacho", factura.NumeroDespacho));
            if (factura.FechaEmbarque.HasValue)
                exportacion.Add(new XElement("FechaEmbarque", factura.FechaEmbarque.Value.ToString("dd-MM-yyyy")));
            if (!string.IsNullOrEmpty(factura.TipoExportacion))
                exportacion.Add(new XElement("TipoExportacion", factura.TipoExportacion));

            encabezado.Add(exportacion);
        }

        /// <summary>
        /// Sección <c>&lt;DatosPagoExterior&gt;</c> para E47: identificación
        /// del proveedor extranjero, tipo de bien/servicio y concepto del
        /// pago. La retención ISR (27% por defecto) viaja en Totales.
        /// </summary>
        private static void GenerarEncabezadoE47(XElement encabezado, Factura factura)
        {
            if (string.IsNullOrEmpty(factura.ProveedorExtranjeroNombre)
                && string.IsNullOrEmpty(factura.ProveedorExtranjeroTaxId))
            {
                return;
            }

            var pagoExt = new XElement("DatosPagoExterior");
            if (!string.IsNullOrEmpty(factura.ProveedorExtranjeroNombre))
                pagoExt.Add(new XElement("NombreProveedorExtranjero", factura.ProveedorExtranjeroNombre));
            if (!string.IsNullOrEmpty(factura.ProveedorExtranjeroTaxId))
                pagoExt.Add(new XElement("IdentificadorExtranjero", factura.ProveedorExtranjeroTaxId));
            if (!string.IsNullOrEmpty(factura.ProveedorExtranjeroPaisCodigo))
                pagoExt.Add(new XElement("PaisProveedor", factura.ProveedorExtranjeroPaisCodigo));
            if (!string.IsNullOrEmpty(factura.ProveedorExtranjeroDireccion))
                pagoExt.Add(new XElement("DireccionProveedorExtranjero", factura.ProveedorExtranjeroDireccion));
            if (!string.IsNullOrEmpty(factura.TipoBienesServiciosAdquiridos))
                pagoExt.Add(new XElement("TipoBienesServiciosAdquiridos", factura.TipoBienesServiciosAdquiridos));
            if (!string.IsNullOrEmpty(factura.ConceptoPagoExterior))
                pagoExt.Add(new XElement("ConceptoPago", factura.ConceptoPagoExterior));

            encabezado.Add(pagoExt);
        }

        /// <summary>
        /// Genera la sección DetallesItems
        /// </summary>
        private XElement GenerarDetallesItems(ICollection<FacturaLinea> lineas)
        {
            var detallesItems = new XElement("DetallesItems");

            foreach (var linea in lineas.OrderBy(l => l.NumeroLinea))
            {
                var item = new XElement("Item");

                item.Add(new XElement("NumeroLinea", linea.NumeroLinea));
                item.Add(new XElement("IndicadorFacturacion", linea.IndicadorFacturacion));
                item.Add(new XElement("NombreItem", linea.NombreItem ?? linea.Descripcion));
                item.Add(new XElement("IndicadorBienoServicio", linea.IndicadorBienoServicio));
                item.Add(new XElement("CantidadItem", FormatearDecimal(linea.Cantidad)));

                if (!string.IsNullOrEmpty(linea.UnidadMedida))
                    item.Add(new XElement("UnidadMedida", linea.UnidadMedida));

                item.Add(new XElement("PrecioUnitarioItem", FormatearDecimal(linea.PrecioUnitario)));
                item.Add(new XElement("MontoItem", FormatearDecimal(linea.Subtotal)));

                // ITBIS por línea
                if (linea.MontoITBIS > 0)
                {
                    item.Add(new XElement("MontoITBIS", FormatearDecimal(linea.MontoITBIS)));
                }

                detallesItems.Add(item);
            }

            return detallesItems;
        }

        /// <summary>
        /// Genera la sección Subtotales (opcional)
        /// </summary>
        private XElement? GenerarSubtotales(Factura factura)
        {
            // Esta sección es opcional según la DGII
            // Se puede agregar información adicional de subtotales aquí
            return null;
        }

        /// <summary>
        /// Firma el XML con certificado digital X.509
        /// </summary>
        public async Task<string> FirmarXMLAsync(XDocument xmlDoc, string certificadoPath, string password)
        {
            try
            {
                // Cargar certificado
                var certificado = new X509Certificate2(certificadoPath, password,
                    X509KeyStorageFlags.Exportable | X509KeyStorageFlags.PersistKeySet);

                // Verificar que el certificado tenga clave privada
                if (!certificado.HasPrivateKey)
                    throw new InvalidOperationException("El certificado no contiene la clave privada");

                // Convertir XML a string
                var xmlString = xmlDoc.ToString();

                // Crear el envelope de firma (implementación básica)
                // En producción, usar una librería como BouncyCastle o System.Security.Cryptography.Xml
                var signedXml = await Task.Run(() =>
                {
                    return FirmarConCertificado(xmlString, certificado);
                });

                return signedXml;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al firmar el XML");
                throw;
            }
        }

        /// <summary>
        /// Implementación básica de firma digital
        /// En producción, usar implementación completa según especificaciones DGII
        /// </summary>
        private string FirmarConCertificado(string xmlContent, X509Certificate2 certificado)
        {
            var doc = new XmlDocument();
            doc.PreserveWhitespace = true;
            doc.LoadXml(xmlContent);

            var signedXml = new SignedXml(doc)
            {
                SigningKey = certificado.GetRSAPrivateKey()
            };

            var reference = new Reference { Uri = "" };
            var env = new XmlDsigEnvelopedSignatureTransform();
            reference.AddTransform(env);
            signedXml.AddReference(reference);

            var keyInfo = new KeyInfo();
            keyInfo.AddClause(new KeyInfoX509Data(certificado));
            signedXml.KeyInfo = keyInfo;

            signedXml.ComputeSignature();
            var xmlDigitalSignature = signedXml.GetXml();

            doc.DocumentElement?.AppendChild(doc.ImportNode(xmlDigitalSignature, true));

            return doc.OuterXml;
        }

        /// <summary>
        /// Genera el código QR para la representación impresa
        /// </summary>
        public string GenerarCodigoQR(Factura factura)
        {
            // Formato del QR según DGII:
            // RNCEmisor_eNCF_FechaEmision_MontoTotal
            var qrContent = $"{_config.RNCEmisor}_{factura.eNCF}_{factura.FechaEmision:dd-MM-yyyy}_{FormatearDecimal(factura.Total)}";

            // En producción, usar librería como QRCoder para generar imagen
            return qrContent;
        }

        /// <summary>
        /// Genera el número de e-CF con el formato E + Tipo + Secuencial
        /// </summary>
        public static string GenerarNumeroECF(string tipoECF, long secuencial)
        {
            // Formato: E + Tipo (2 dígitos) + Secuencial (10 dígitos)
            // Ejemplo: E310000000001
            return $"E{tipoECF}{secuencial:D10}";
        }

        /// <summary>
        /// Valida que el XML cumpla con el esquema XSD de la DGII
        /// </summary>
        public bool ValidarEsquemaXML(string xmlContent, string xsdPath)
        {
            try
            {
                var settings = new XmlReaderSettings();
                settings.ValidationType = ValidationType.Schema;
                settings.Schemas.Add("", xsdPath);

                using (var reader = XmlReader.Create(new StringReader(xmlContent), settings))
                {
                    while (reader.Read()) { }
                }

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error de validación XSD");
                return false;
            }
        }

        /// <summary>
        /// Formatea un decimal al formato requerido por DGII (punto como separador decimal)
        /// </summary>
        private static string FormatearDecimal(decimal valor)
        {
            return valor.ToString("F2", System.Globalization.CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Construye un nodo <FormaPago> con el código DGII y el monto formateado.
        /// </summary>
        private static XElement CrearFormaPago(string tipoPagoCodigo, decimal monto)
        {
            var formaPago = new XElement("FormaPago");
            formaPago.Add(new XElement("TipoPago", tipoPagoCodigo));
            formaPago.Add(new XElement("MontoPago",
                monto.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)));
            return formaPago;
        }
    }
}
