using Facturapro.Data;
using Facturapro.Models.Entities;
using Facturapro.Models.Entities.Enums;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Services.Vehiculos
{
    /// <summary>
    /// Servicio de auto-generación de documentos del expediente de un vehículo tras una venta POS.
    /// Cuando una Factura incluye líneas con VehiculoId, este servicio genera automáticamente los
    /// documentos legales típicos del dealer dominicano para cada vehículo vendido:
    ///
    /// 1. <b>ActoVenta</b> — SIEMPRE (es el documento de traspaso de propiedad).
    /// 2. <b>ContratoCompraventa</b> — SIEMPRE (es el contrato privado de compraventa).
    /// 3. <b>CartaRuta</b> — solo si el vehículo sale por una ruta (en la v1, siempre — el operador puede omitirla).
    /// 4. <b>CartaCompromiso</b> — solo si el cliente requiere carta de compromiso (omitir por ahora, queda como stub futuro).
    /// 5. <b>AcuerdoPago</b> — solo si la venta es a CRÉDITO (TipoPago != 1).
    ///
    /// Los documentos se persisten en <see cref="VehiculoDocumento"/> con TipoDocumento = slug de la
    /// categoría (siguiendo ADR-007) y se registra el evento correspondiente en el timeline del
    /// vehículo y del cliente (siguiendo ADR-009 para stubs).
    /// </summary>
    public interface IVehiculoExpedienteAutoDocService
    {
        /// <summary>
        /// Genera todos los documentos automáticos del expediente para cada vehículo vendido en una Factura.
        /// Idempotente: si un documento de la misma categoría ya existe para este vehículo, no lo duplica.
        /// </summary>
        Task<int> GenerarDocumentosPostVentaAsync(int facturaId, string usuarioId);

        /// <summary>
        /// Genera documentos para un único vehículo (usado en el flujo de DuplicarComoProducto).
        /// </summary>
        Task<int> GenerarDocumentosParaVehiculoAsync(int vehiculoId, int clienteId, decimal precio,
            string? metodoPago, int? facturaId, string usuarioId);
    }

    public class VehiculoExpedienteAutoDocService : IVehiculoExpedienteAutoDocService
    {
        private readonly ApplicationDbContext _context;
        private readonly IGeneradorActoVentaService _generadorActoVenta;
        private readonly IGeneradorContratoCompraventaService _generadorContrato;
        private readonly IGeneradorCartaRutaService _generadorCartaRuta;
        private readonly IGeneradorCartaCompromisoService _generadorCartaCompromiso;
        private readonly IGeneradorAcuerdoPagoService _generadorAcuerdoPago;
        private readonly IVehiculoTimelineService _timeline;
        private readonly ILogger<VehiculoExpedienteAutoDocService> _logger;

        public VehiculoExpedienteAutoDocService(
            ApplicationDbContext context,
            IGeneradorActoVentaService generadorActoVenta,
            IGeneradorContratoCompraventaService generadorContrato,
            IGeneradorCartaRutaService generadorCartaRuta,
            IGeneradorCartaCompromisoService generadorCartaCompromiso,
            IGeneradorAcuerdoPagoService generadorAcuerdoPago,
            IVehiculoTimelineService timeline,
            ILogger<VehiculoExpedienteAutoDocService> logger)
        {
            _context = context;
            _generadorActoVenta = generadorActoVenta;
            _generadorContrato = generadorContrato;
            _generadorCartaRuta = generadorCartaRuta;
            _generadorCartaCompromiso = generadorCartaCompromiso;
            _generadorAcuerdoPago = generadorAcuerdoPago;
            _timeline = timeline;
            _logger = logger;
        }

        public async Task<int> GenerarDocumentosPostVentaAsync(int facturaId, string usuarioId)
        {
            var factura = await _context.Facturas
                .Include(f => f.Lineas)
                .FirstOrDefaultAsync(f => f.Id == facturaId);

            if (factura == null)
            {
                _logger.LogWarning("AutoDoc: factura {FacturaId} no encontrada.", facturaId);
                return 0;
            }

            // Detectar las líneas que son vehículos (tienen VehiculoId)
            var lineasVehiculo = factura.Lineas?
                .Where(l => l.VehiculoId.HasValue)
                .ToList() ?? new List<FacturaLinea>();

            if (lineasVehiculo.Count == 0)
            {
                _logger.LogDebug("AutoDoc: factura {FacturaId} no incluye vehículos.", facturaId);
                return 0;
            }

            int totalGenerados = 0;

            foreach (var linea in lineasVehiculo)
            {
                var vehiculoId = linea.VehiculoId!.Value;
                var generados = await GenerarDocumentosParaVehiculoAsync(
                    vehiculoId,
                    factura.ClienteId,
                    linea.Subtotal + linea.MontoITBIS,
                    factura.TipoPago == 2 ? "Crédito" : "Contado",
                    facturaId,
                    usuarioId);
                totalGenerados += generados;
            }

            _logger.LogInformation(
                "AutoDoc: factura {FacturaId} generó {Count} documento(s) del expediente para {Vehiculos} vehículo(s).",
                facturaId, totalGenerados, lineasVehiculo.Count);

            return totalGenerados;
        }

        public async Task<int> GenerarDocumentosParaVehiculoAsync(int vehiculoId, int clienteId, decimal precio,
            string? metodoPago, int? facturaId, string usuarioId)
        {
            int count = 0;

            // Calcular precio total de venta (subtotal + ITBIS)
            var precioTotal = precio;

            // 1. Acto de venta — SIEMPRE
            if (await GenerarActoVentaAsync(vehiculoId, clienteId, precioTotal, metodoPago, facturaId, usuarioId))
                count++;

            // 2. Contrato compraventa — SIEMPRE
            if (await GenerarContratoAsync(vehiculoId, clienteId, precioTotal, metodoPago, facturaId, usuarioId))
                count++;

            // 3. Carta de ruta — siempre se genera (es el documento de salida)
            //    Si el operador no la necesita, puede eliminarla manualmente desde el expediente.
            if (await GenerarCartaRutaAsync(vehiculoId, clienteId, facturaId, usuarioId))
                count++;

            // 4. Acuerdo de pago — SOLO si la venta es a crédito (TipoPago = 2)
            if (metodoPago == "Crédito")
            {
                if (await GenerarAcuerdoPagoAsync(vehiculoId, clienteId, precioTotal, facturaId, usuarioId))
                    count++;
            }

            return count;
        }

        // === Métodos privados de generación por categoría ===

        private async Task<bool> GenerarActoVentaAsync(int vehiculoId, int clienteId, decimal precio, string? metodoPago, int? facturaId, string usuarioId)
        {
            try
            {
                if (await ExisteDocumentoAsync(vehiculoId, "ActoVenta", facturaId)) return false;

                var bytes = await _generadorActoVenta.GenerarAsync(vehiculoId, clienteId, precio, metodoPago, usuarioId);
                var nombreArchivo = $"ActoVenta_{vehiculoId}_{DateTime.Now:yyyyMMddHHmmss}.docx";

                await PersistirAsync(vehiculoId, clienteId, "ActoVenta", nombreArchivo, bytes, facturaId, usuarioId);
                _logger.LogInformation("AutoDoc: ActoVenta generado para vehículo {VehiculoId}.", vehiculoId);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "AutoDoc: error generando ActoVenta para vehículo {VehiculoId}.", vehiculoId);
                return false;
            }
        }

        private async Task<bool> GenerarContratoAsync(int vehiculoId, int clienteId, decimal precio, string? metodoPago, int? facturaId, string usuarioId)
        {
            try
            {
                if (await ExisteDocumentoAsync(vehiculoId, "ContratoCompraventa", facturaId)) return false;

                var bytes = await _generadorContrato.GenerarAsync(
                    vehiculoId, clienteId, precio,
                    reservaMonto: 0m,
                    metodoPago: metodoPago ?? "Contado",
                    fechaEntrega: DateTime.Now,
                    usuarioId: usuarioId);
                var nombreArchivo = $"ContratoCompraventa_{vehiculoId}_{DateTime.Now:yyyyMMddHHmmss}.docx";

                await PersistirAsync(vehiculoId, clienteId, "ContratoCompraventa", nombreArchivo, bytes, facturaId, usuarioId);
                _logger.LogInformation("AutoDoc: ContratoCompraventa generado para vehículo {VehiculoId}.", vehiculoId);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "AutoDoc: error generando ContratoCompraventa para vehículo {VehiculoId}.", vehiculoId);
                return false;
            }
        }

        private async Task<bool> GenerarCartaRutaAsync(int vehiculoId, int clienteId, int? facturaId, string usuarioId)
        {
            try
            {
                if (await ExisteDocumentoAsync(vehiculoId, "CartaRuta", facturaId)) return false;

                // Stub funcional — genera un documento válido con los datos del vehículo
                var bytes = await _generadorCartaRuta.GenerarAsync(
                    vehiculoId, clienteId,
                    rutaDescripcion: "Salida del dealer hacia destino del cliente",
                    paradas: "Patio del dealer",
                    kmSalida: 0,
                    kmLlegada: null,
                    fecha: DateTime.Now,
                    nota: $"Carta de ruta generada automáticamente tras venta (Factura #{facturaId}).",
                    usuarioId: usuarioId);

                var nombreArchivo = $"CartaRuta_{vehiculoId}_{DateTime.Now:yyyyMMddHHmmss}.docx";

                await PersistirAsync(vehiculoId, clienteId, "CartaRuta", nombreArchivo, bytes, facturaId, usuarioId);
                _logger.LogInformation("AutoDoc: CartaRuta generada para vehículo {VehiculoId}.", vehiculoId);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "AutoDoc: error generando CartaRuta para vehículo {VehiculoId}.", vehiculoId);
                return false;
            }
        }

        private async Task<bool> GenerarAcuerdoPagoAsync(int vehiculoId, int clienteId, decimal precio, int? facturaId, string usuarioId)
        {
            try
            {
                if (await ExisteDocumentoAsync(vehiculoId, "AcuerdoPago", facturaId)) return false;

                // Stub funcional — genera un acuerdo de pago con los datos del vehículo + precio
                // (en la v1, el operador completa los términos en Word antes de imprimir)
                var numeroCuotas = 12;
                var montoCuota = Math.Round(precio / numeroCuotas, 2);
                var bytes = await _generadorAcuerdoPago.GenerarAsync(
                    vehiculoId, clienteId,
                    montoTotal: precio,
                    numeroCuotas: numeroCuotas,
                    montoCuota: montoCuota,
                    frecuencia: "Mensual",
                    fechaPrimeraCuota: DateTime.Now.AddMonths(1),
                    garantia: $"Vehículo VIN {vehiculoId} en garantía prendaria",
                    diasGracia: 5,
                    porcentajeMora: 2.0m,
                    nota: $"Acuerdo de pago generado automáticamente tras venta a crédito (Factura #{facturaId}).",
                    usuarioId: usuarioId);

                var nombreArchivo = $"AcuerdoPago_{vehiculoId}_{DateTime.Now:yyyyMMddHHmmss}.docx";

                await PersistirAsync(vehiculoId, clienteId, "AcuerdoPago", nombreArchivo, bytes, facturaId, usuarioId);
                _logger.LogInformation("AutoDoc: AcuerdoPago generado para vehículo {VehiculoId}.", vehiculoId);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "AutoDoc: error generando AcuerdoPago para vehículo {VehiculoId}.", vehiculoId);
                return false;
            }
        }

        // === Helpers ===

        private async Task<bool> ExisteDocumentoAsync(int vehiculoId, string tipoDocumento, int? facturaId)
        {
            return await _context.VehiculoDocumentos
                .AnyAsync(d => d.VehiculoId == vehiculoId
                            && d.TipoDocumento == tipoDocumento
                            && d.FacturaId == facturaId);
        }

        private async Task PersistirAsync(int vehiculoId, int clienteId, string tipoDocumento,
            string nombreArchivo, byte[] bytes, int? facturaId, string usuarioId)
        {
            var vehiculo = await _context.Vehiculos.FindAsync(vehiculoId);
            var vinFolder = vehiculo?.VIN ?? $"vehiculo-{vehiculoId}";
            var ext = Path.GetExtension(nombreArchivo);
            if (string.IsNullOrEmpty(ext)) ext = ".docx";

            var folderWeb = Path.Combine("uploads", "vehiculos", "expediente", vinFolder);
            var folderFs = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", folderWeb);
            Directory.CreateDirectory(folderFs);

            var filename = $"{Guid.NewGuid()}{ext}";
            var rutaFisica = Path.Combine(folderFs, filename);
            await System.IO.File.WriteAllBytesAsync(rutaFisica, bytes);

            var doc = new VehiculoDocumento
            {
                VehiculoId = vehiculoId,
                ClienteId = clienteId,
                TipoDocumento = tipoDocumento,
                NombreArchivo = nombreArchivo,
                RutaArchivo = $"/{folderWeb.Replace('\\', '/')}/{filename}",
                TipoMime = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                TamanoBytes = bytes.LongLength,
                SubidoPorId = usuarioId,
                FechaSubida = DateTime.Now,
                FacturaId = facturaId,
                Origen = "AutoGenerado",
                Notas = $"Generado automáticamente tras la venta (Factura #{facturaId})"
            };
            _context.VehiculoDocumentos.Add(doc);
            await _context.SaveChangesAsync();

            // Registrar en el timeline del vehículo
            await _timeline.RegistrarAsync(
                vehiculoId,
                tipoEvento: Facturapro.Models.Entities.Enums.TipoEventoVehiculo.DocumentoGenerado,
                usuarioId: usuarioId,
                descripcion: $"Documento auto-generado: {tipoDocumento} — {nombreArchivo}",
                visibleEnExpediente: true);
        }
    }
}
