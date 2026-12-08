using Facturapro.Data;
using Facturapro.Models;
using Facturapro.Models.Entities;
using Facturapro.Models.Entities.Enums;
using Facturapro.Models.ViewModels;
using Facturapro.Services.Comisiones;
using Facturapro.Services.DGII;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace Facturapro.Services.Vehiculos
{
    public interface IVehiculoVentaWizardService
    {
        Task<VehiculoVentaWizardViewModel> PrepararWizardAsync(int vehiculoId, string usuarioId);
        Task<ResultadoCierreVentaDto> ProcesarCierreVentaAsync(VehiculoVentaWizardViewModel model, string usuarioId);
    }

    public class VehiculoVentaWizardService : IVehiculoVentaWizardService
    {
        private readonly ApplicationDbContext _context;
        private readonly IVehiculoService _vehiculoService;
        private readonly IVehiculoTimelineService _timeline;
        private readonly IVehiculoExpedienteAutoDocService _autoDocService;
        private readonly IComisionService _comisionService;
        private readonly RangoNumeracionService _rangoService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<VehiculoVentaWizardService> _logger;
        private readonly IVehiculoFotoService _fotos;
        private readonly IWebHostEnvironment _environment;

        public VehiculoVentaWizardService(
            ApplicationDbContext context,
            IVehiculoService vehiculoService,
            IVehiculoTimelineService timeline,
            IVehiculoExpedienteAutoDocService autoDocService,
            IComisionService comisionService,
            RangoNumeracionService rangoService,
            UserManager<ApplicationUser> userManager,
            ILogger<VehiculoVentaWizardService> logger,
            IVehiculoFotoService fotos, IWebHostEnvironment environment)
        {
            _context = context;
            _vehiculoService = vehiculoService;
            _timeline = timeline;
            _autoDocService = autoDocService;
            _comisionService = comisionService;
            _rangoService = rangoService;
            _userManager = userManager;
            _logger = logger;
            _fotos = fotos;
            _environment = environment;
        }

        public async Task<VehiculoVentaWizardViewModel> PrepararWizardAsync(int vehiculoId, string usuarioId)
        {
            var vehiculo = await _context.Vehiculos
                .Include(v => v.Marca)
                .Include(v => v.Modelo)
                .Include(v => v.Color)
                .Include(v => v.Gastos)
                .FirstOrDefaultAsync(v => v.Id == vehiculoId);

            if (vehiculo == null)
                throw new InvalidOperationException($"Vehículo con ID {vehiculoId} no encontrado.");

            var precioSugerido = vehiculo.PrecioPromocion.HasValue && vehiculo.PromocionVigenteHasta >= DateTime.Today
                ? vehiculo.PrecioPromocion.Value
                : (vehiculo.PrecioVentaPublico ?? vehiculo.PrecioLista ?? vehiculo.CostoTotalReal);

            var clientes = await _context.Clientes.Where(c => c.Activo).OrderBy(c => c.Nombre).ToListAsync();
            var vendedores = await _userManager.Users.ToListAsync();
            var financieras = await _context.Financieras.OrderBy(f => f.Nombre).ToListAsync();
            var marcas = await _context.Marcas.Where(m => m.Activo).OrderBy(m => m.Nombre).ToListAsync();

            var vm = new VehiculoVentaWizardViewModel
            {
                VehiculoId = vehiculo.Id,
                VIN = vehiculo.VIN,
                Marca = vehiculo.Marca?.Nombre ?? "Sin Marca",
                Modelo = vehiculo.Modelo?.Nombre ?? "Sin Modelo",
                Anio = vehiculo.Anio,
                Color = vehiculo.Color?.Nombre ?? "Sin Color",
                Placa = vehiculo.Placa ?? "Sin Placa",
                EstadoActual = vehiculo.Estado,
                PrecioCompraBase = vehiculo.PrecioCompra ?? 0m,
                TotalGastosReacondicionamiento = vehiculo.TotalGastosCapitalizables,
                CostoTotalReal = vehiculo.CostoTotalReal,
                PrecioLista = vehiculo.PrecioLista,
                PrecioSugerido = precioSugerido,
                PrecioAcordado = precioSugerido,
                VendedorUsuarioId = usuarioId,
                ClientesDisponibles = clientes,
                VendedoresDisponibles = vendedores,
                FinancierasDisponibles = financieras,
                MarcasDisponibles = marcas
            };

            // Cargar configuración de gastos legales de la empresa
            var configEmpresa = await _context.ConfiguracionEmpresas.OrderByDescending(c => c.Id).FirstOrDefaultAsync();
            bool cobrarLegales = configEmpresa?.CobrarGastosLegalesPorDefecto ?? true;
            bool facturarLegales = configEmpresa?.FacturarGastosLegalesPorDefecto ?? true;
            decimal pctTraspaso = configEmpresa?.PorcentajeTraspasoDGII ?? 2.0m;
            decimal costoActo = configEmpresa?.CostoActoVentaDefecto ?? 3500.0m;
            decimal costoCarta = configEmpresa?.CostoCartaRutaDefecto ?? 1500.0m;
            decimal costoOtros = configEmpresa?.CostoOtrosGastosLegalesDefecto ?? 0.0m;

            vm.CobrarGastosLegales = cobrarLegales;
            vm.FacturarGastosLegales = facturarLegales;
            vm.GastosTraspaso = cobrarLegales ? Math.Round(precioSugerido * (pctTraspaso / 100m), 2) : 0m;
            vm.GastosActoVenta = cobrarLegales ? costoActo : 0m;
            vm.GastosCartaRuta = cobrarLegales ? costoCarta : 0m;
            vm.GastosOtrosLegales = cobrarLegales ? costoOtros : 0m;

            // Detectar si el vehículo tiene un abono previo de separación activo
            var separacionActiva = await _context.VehiculoSeparaciones
                .Include(s => s.Cliente)
                .Where(s => s.VehiculoId == vehiculo.Id && s.Estado == "Activa")
                .OrderByDescending(s => s.FechaSeparacion)
                .FirstOrDefaultAsync();

            if (separacionActiva != null)
            {
                vm.SeparacionId = separacionActiva.Id;
                vm.SeparacionMontoAbonado = separacionActiva.MontoAbono;
                vm.SeparacionRecibo = separacionActiva.NumeroRecibo;
                vm.ClienteId = separacionActiva.ClienteId;
                vm.MontoEfectivo = separacionActiva.MontoAbono;
            }

            vm.ModelosTradeInDisponibles = await _context.Modelos.Where(m => m.Activo).Include(m => m.Marca).OrderBy(m => m.Nombre).ToListAsync();
            return vm;
        }

        public async Task<ResultadoCierreVentaDto> ProcesarCierreVentaAsync(VehiculoVentaWizardViewModel model, string usuarioId)
        {
            if (model.TieneTradeIn)
            {
                var errorFotos = model.FotosTradeIn.Validar().FirstOrDefault();
                if (errorFotos.Error != null)
                    return new ResultadoCierreVentaDto { Success = false, Mensaje = errorFotos.Error };
                if (string.IsNullOrWhiteSpace(model.TradeInVIN) || model.TradeInVIN.Trim().Length != 17 || model.TradeInValorTasacion <= 0)
                    return new ResultadoCierreVentaDto { Success = false, Mensaje = "La parte de pago requiere VIN de 17 caracteres y una tasación mayor a cero." };
                var vin = model.TradeInVIN.Trim().ToUpperInvariant();
                if (await _context.Vehiculos.AnyAsync(v => v.VIN == vin))
                    return new ResultadoCierreVentaDto { Success = false, Mensaje = "El vehículo de parte de pago ya está registrado. Revisa su VIN antes de confirmar la venta." };
            }
            var archivosPartePago = new List<string>();
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // Resolver un usuario válido para auditoría y claves foráneas
                string resolvedUserId = usuarioId;
                if (string.IsNullOrWhiteSpace(resolvedUserId) && !string.IsNullOrWhiteSpace(model.VendedorUsuarioId))
                {
                    resolvedUserId = model.VendedorUsuarioId;
                }
                if (string.IsNullOrWhiteSpace(resolvedUserId))
                {
                    var primerUsuario = await _context.Users.Select(u => u.Id).FirstOrDefaultAsync();
                    resolvedUserId = primerUsuario ?? string.Empty;
                }

                var vehiculo = await _context.Vehiculos
                    .Include(v => v.Marca)
                    .Include(v => v.Modelo)
                    .Include(v => v.Color)
                    .FirstOrDefaultAsync(v => v.Id == model.VehiculoId);

                if (vehiculo == null)
                    throw new InvalidOperationException($"El vehículo con ID {model.VehiculoId} no existe.");

                if (vehiculo.Estado == "Vendido" || vehiculo.Estado == "Entregado")
                    throw new InvalidOperationException($"El vehículo {vehiculo.VIN} ya se encuentra vendido.");

                // 1. Resolver o Crear Cliente
                Cliente cliente;
                if (model.CrearNuevoCliente || !model.ClienteId.HasValue || model.ClienteId.Value == 0)
                {
                    if (string.IsNullOrWhiteSpace(model.NuevoClienteNombre))
                        throw new InvalidOperationException("El nombre del cliente es obligatorio.");

                    cliente = new Cliente
                    {
                        Nombre = model.NuevoClienteNombre.Trim(),
                        Apellido = model.NuevoClienteApellido?.Trim() ?? string.Empty,
                        RNC = model.NuevoClienteRncCedula?.Trim() ?? string.Empty,
                        NIF = model.NuevoClienteRncCedula?.Trim() ?? string.Empty,
                        TipoCliente = 1, // 1 = Comprador
                        Telefono = model.NuevoClienteTelefono?.Trim(),
                        Email = model.NuevoClienteEmail?.Trim(),
                        Direccion = model.NuevoClienteDireccion?.Trim(),
                        FechaAlta = DateTime.Now,
                        Activo = true
                    };
                    _context.Clientes.Add(cliente);
                    await _context.SaveChangesAsync();
                }
                else
                {
                    cliente = await _context.Clientes.FirstOrDefaultAsync(c => c.Id == model.ClienteId.Value)
                        ?? throw new InvalidOperationException("Cliente seleccionado no válido.");
                }

                // 2. Procesar Trade-In si aplica
                Vehiculo? vehiculoTradeIn = null;
                if (model.TieneTradeIn && !string.IsNullOrWhiteSpace(model.TradeInVIN) && model.TradeInValorTasacion > 0)
                {
                    var vinTradeIn = model.TradeInVIN.ToUpper().Trim();
                    
                    var marcaTradeIn = await _context.Marcas.FirstOrDefaultAsync(m => m.Nombre.ToLower() == (model.TradeInMarca ?? "").Trim().ToLower());
                    var modeloTradeIn = marcaTradeIn == null ? null : await _context.Modelos.FirstOrDefaultAsync(m => m.MarcaId == marcaTradeIn.Id && m.Nombre.ToLower() == (model.TradeInModelo ?? "").Trim().ToLower());
                    if (marcaTradeIn == null || modeloTradeIn == null)
                        throw new InvalidOperationException("Selecciona una marca y modelo existentes para el vehículo recibido como parte de pago.");
                    var marcaId = marcaTradeIn.Id;
                    var modeloId = modeloTradeIn.Id;
                    if (!string.IsNullOrWhiteSpace(model.TradeInMarca))
                    {
                        var marcaExistente = await _context.Marcas.FirstOrDefaultAsync(m => m.Nombre.ToLower() == model.TradeInMarca.ToLower());
                        if (marcaExistente != null) marcaId = marcaExistente.Id;
                    }

                    var sucursalId = vehiculo.SucursalId;
                    var almacenId = vehiculo.AlmacenId;

                    vehiculoTradeIn = new Vehiculo
                    {
                        VIN = vinTradeIn,
                        MarcaId = marcaId,
                        ModeloId = modeloId,
                        Anio = model.TradeInAnio ?? DateTime.Now.Year,
                        Kilometraje = model.TradeInKilometraje ?? 0,
                        Placa = model.TradeInPlaca?.Trim(),
                        Condicion = model.TradeInCondicion ?? "Usado",
                        Origen = "TradeIn",
                        Estado = "Recibido",
                        PrecioCompra = model.TradeInValorTasacion,
                        PrecioLista = model.TradeInValorTasacion * 1.20m,
                        PrecioVentaPublico = model.TradeInValorTasacion * 1.20m,
                        SucursalId = sucursalId,
                        AlmacenId = almacenId,
                        FechaIngreso = DateTime.Now,
                        ClientePropietarioId = cliente.Id,
                        UsuarioRecibioId = string.IsNullOrWhiteSpace(resolvedUserId) ? null : resolvedUserId,
                        NotasGenerales = $"Vehículo recibido como Trade-In en la venta de {vehiculo.VIN}. {model.TradeInNotas}",
                        Activo = true
                    };

                    _context.Vehiculos.Add(vehiculoTradeIn);
                    await _context.SaveChangesAsync();

                    foreach (var foto in model.FotosTradeIn.Archivos())
                    {
                        var guardada = await _fotos.SubirAsync(vehiculoTradeIn.Id, foto.Archivo!, foto.Descripcion, resolvedUserId);
                        archivosPartePago.Add(guardada.RutaArchivo);
                    }

                    var tradeInRegistro = new VehiculoTradeIn
                    {
                        VehiculoId = vehiculoTradeIn.Id,
                        ClienteOrigenId = cliente.Id,
                        VehiculoEntregadoVIN = vinTradeIn,
                        VehiculoEntregadoDescripcion = $"{model.TradeInMarca} {model.TradeInModelo} {model.TradeInAnio}".Trim(),
                        ValoracionTradeIn = model.TradeInValorTasacion,
                        AplicadoAVehiculoNuevoId = vehiculo.Id,
                        FechaTradeIn = DateTime.Now,
                        Notas = model.TradeInNotas
                    };
                    _context.VehiculoTradeIns.Add(tradeInRegistro);
                    await _context.SaveChangesAsync();

                    await _timeline.RegistrarAsync(
                        vehiculoId: vehiculoTradeIn.Id,
                        tipoEvento: TipoEventoVehiculo.Recepcion,
                        usuarioId: resolvedUserId,
                        descripcion: $"Vehículo ingresado por Trade-In en la venta de {vehiculo.Marca?.Nombre} {vehiculo.Modelo?.Nombre} (VIN: {vehiculo.VIN}). Tasación: RD$ {model.TradeInValorTasacion:N2}");
                }

                // 3. Procesar Solicitud de Financiamiento si aplica
                if (model.TieneFinanciamiento && model.FinancieraId.HasValue && model.MontoFinanciado > 0)
                {
                    var solicitud = new SolicitudFinanciamiento
                    {
                        VehiculoId = vehiculo.Id,
                        ClienteId = cliente.Id,
                        FinancieraId = model.FinancieraId.Value,
                        MontoSolicitado = model.MontoFinanciado,
                        PlazoMeses = model.PlazoMeses,
                        TasaPropuesta = model.TasaInteresAnual,
                        CuotaMensual = model.CuotaMensualEstimada,
                        MontoAprobado = model.MontoFinanciado,
                        PlazoAprobado = model.PlazoMeses,
                        TasaAprobada = model.TasaInteresAnual,
                        CuotaAprobada = model.CuotaMensualEstimada,
                        Estado = EstadoSolicitudFinanciamiento.Aprobada,
                        FechaSolicitud = DateTime.Now,
                        FechaRespuesta = DateTime.Now,
                        Observaciones = "Financiamiento formalizado automáticamente en el Asistente de Cierre de Venta."
                    };
                    _context.SolicitudesFinanciamiento.Add(solicitud);
                    await _context.SaveChangesAsync();
                }

                // 4. Crear Factura e-CF o Factura Comercial Interna
                var subtotalVehiculo = model.PrecioAcordado - model.Descuento;

                // Gastos Legales y Gestoría:
                // Se cobran en la liquidación si CobrarGastosLegales es true.
                // Se desglosan en la Factura Fiscal e-CF solo si FacturarGastosLegales es true.
                bool cobrarLegales = model.CobrarGastosLegales;
                bool facturarLegales = cobrarLegales && model.FacturarGastosLegales;

                decimal gastosLegalesFacturados = facturarLegales ? model.TotalGastosLegales : 0m;
                var totalFactura = subtotalVehiculo + gastosLegalesFacturados + model.GastosSeguro + model.GastosAccesorios;

                // Validación de RNC según normativa dominicana DGII:
                // Si el cliente no tiene RNC registrado, no puede emitirse Crédito Fiscal (E31/B01).
                var docCliente = cliente.RNC ?? cliente.NIF ?? string.Empty;
                bool tieneRncValido = !string.IsNullOrWhiteSpace(docCliente) && docCliente.Trim().Length >= 9;

                string? tipoEcfFinal = model.TipoECF;
                bool emitirFiscal = model.GenerarFacturaFiscal && tipoEcfFinal != "00" && !string.IsNullOrWhiteSpace(tipoEcfFinal);

                if (emitirFiscal && tipoEcfFinal == "31" && !tieneRncValido)
                {
                    _logger.LogInformation("Cliente {ClienteId} ({Nombre}) no posee RNC. Cambiando tipo de comprobante de Crédito Fiscal (E31) a Consumo (E32).", cliente.Id, cliente.NombreCompleto);
                    tipoEcfFinal = "32"; // Fallback a Consumo
                }

                string? encfAsignado = null;
                if (emitirFiscal && tipoEcfFinal != null)
                {
                    try
                    {
                        var resultadoRango = await _rangoService.ObtenerSiguienteNumeroAsync(tipoEcfFinal);
                        if (resultadoRango.Exito)
                        {
                            encfAsignado = resultadoRango.Mensaje;
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "No se pudo obtener eNCF automático del rango. Se creará factura interna.");
                    }
                }

                var vendedor = !string.IsNullOrWhiteSpace(model.VendedorUsuarioId)
                    ? await _userManager.FindByIdAsync(model.VendedorUsuarioId)
                    : null;
                var nombreVendedor = vendedor?.NombreCompleto ?? "Asesor de Ventas";

                var uniqueSuffix = $"{DateTime.Now:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..4]}";
                var numeroFactura = emitirFiscal && !string.IsNullOrEmpty(encfAsignado)
                    ? $"VENTA-{uniqueSuffix}-{vehiculo.Id}"
                    : $"FAC-INT-{uniqueSuffix}-{vehiculo.Id}";

                var factura = new Factura
                {
                    NumeroFactura = numeroFactura,
                    eNCF = encfAsignado,
                    TipoECF = emitirFiscal ? tipoEcfFinal : null,
                    ClienteId = cliente.Id,
                    FechaEmision = DateTime.Now,
                    FechaVencimiento = DateTime.Now.AddDays(30),
                    Estado = "Emitida",
                    EstadoDGII = encfAsignado != null ? "Pendiente" : "NoAplica",
                    TipoPago = (model.TieneFinanciamiento || model.MontoFinanciado > 0) ? 2 : 1, // 1=Contado, 2=Credito
                    UsuarioId = string.IsNullOrWhiteSpace(resolvedUserId) ? null : resolvedUserId,
                    NombreVendedor = nombreVendedor,
                    Subtotal = subtotalVehiculo,
                    MontoITBIS = 0m,
                    TotalITBIS = 0m,
                    Total = totalFactura,
                    TotalDOP = totalFactura,
                    TasaCambio = 1.0m,
                    MontoEfectivo = model.MontoEfectivo,
                    MontoTarjeta = model.MontoTarjeta,
                    MontoTransferencia = model.MontoTransferencia,
                    MontoCheque = model.MontoCheque
                };

                _context.Facturas.Add(factura);
                await _context.SaveChangesAsync();

                // Línea principal de vehículo
                var lineaVehiculo = new FacturaLinea
                {
                    FacturaId = factura.Id,
                    NumeroLinea = 1,
                    NombreItem = $"{vehiculo.Marca?.Nombre} {vehiculo.Modelo?.Nombre} {vehiculo.Anio}".Trim(),
                    Descripcion = $"Venta de vehículo {vehiculo.Marca?.Nombre} {vehiculo.Modelo?.Nombre} {vehiculo.Anio}, Color: {vehiculo.Color?.Nombre}, VIN: {vehiculo.VIN}, Placa: {vehiculo.Placa}",
                    VehiculoId = vehiculo.Id,
                    UnidadMedida = "43", // 43 = Vehículo en DGII
                    Cantidad = 1,
                    PrecioUnitario = model.PrecioAcordado,
                    Descuento = model.PrecioAcordado > 0 ? Math.Round((model.Descuento / model.PrecioAcordado) * 100, 2) : 0,
                    MontoDescuento = model.Descuento,
                    Subtotal = subtotalVehiculo,
                    MontoITBIS = 0m,
                    Orden = 1
                };
                _context.FacturaLineas.Add(lineaVehiculo);

                int lineaNum = 2;

                // Solo si la factura se configuró para incluir gastos legales se agregan las líneas de gestoría:
                if (facturarLegales)
                {
                    if (model.GastosTraspaso > 0)
                    {
                        _context.FacturaLineas.Add(new FacturaLinea
                        {
                            FacturaId = factura.Id,
                            NumeroLinea = lineaNum++,
                            NombreItem = "Impuesto de Traspaso de Matrícula (2% DGII)",
                            Descripcion = "Impuesto sobre transferencia de vehículos de motor ante la DGII",
                            UnidadMedida = "99",
                            Cantidad = 1,
                            PrecioUnitario = model.GastosTraspaso,
                            Subtotal = model.GastosTraspaso,
                            MontoITBIS = 0m,
                            Orden = lineaNum
                        });
                    }

                    if (model.GastosActoVenta > 0)
                    {
                        _context.FacturaLineas.Add(new FacturaLinea
                        {
                            FacturaId = factura.Id,
                            NumeroLinea = lineaNum++,
                            NombreItem = "Honorarios Notaría y Acto de Venta",
                            Descripcion = "Redacción, instrumentación y legalización notarial de firmas",
                            UnidadMedida = "99",
                            Cantidad = 1,
                            PrecioUnitario = model.GastosActoVenta,
                            Subtotal = model.GastosActoVenta,
                            MontoITBIS = 0m,
                            Orden = lineaNum
                        });
                    }

                    if (model.GastosCartaRuta > 0)
                    {
                        _context.FacturaLineas.Add(new FacturaLinea
                        {
                            FacturaId = factura.Id,
                            NumeroLinea = lineaNum++,
                            NombreItem = "Carta de Ruta Provisional",
                            Descripcion = "Documento legal de libre tránsito vehicular provisional",
                            UnidadMedida = "99",
                            Cantidad = 1,
                            PrecioUnitario = model.GastosCartaRuta,
                            Subtotal = model.GastosCartaRuta,
                            MontoITBIS = 0m,
                            Orden = lineaNum
                        });
                    }

                    if (model.GastosOtrosLegales > 0)
                    {
                        _context.FacturaLineas.Add(new FacturaLinea
                        {
                            FacturaId = factura.Id,
                            NumeroLinea = lineaNum++,
                            NombreItem = "Gestoría y Trámites Vehiculares Adicionales",
                            Descripcion = "Gestión de marbetes, placas o trámites legales complementarios",
                            UnidadMedida = "99",
                            Cantidad = 1,
                            PrecioUnitario = model.GastosOtrosLegales,
                            Subtotal = model.GastosOtrosLegales,
                            MontoITBIS = 0m,
                            Orden = lineaNum
                        });
                    }
                }

                if (model.GastosSeguro > 0)
                {
                    _context.FacturaLineas.Add(new FacturaLinea
                    {
                        FacturaId = factura.Id,
                        NumeroLinea = lineaNum++,
                        NombreItem = "Póliza de Seguro de Vehículo",
                        Descripcion = "Emisión y cobertura inicial de seguro vehicular",
                        UnidadMedida = "99",
                        Cantidad = 1,
                        PrecioUnitario = model.GastosSeguro,
                        Subtotal = model.GastosSeguro,
                        MontoITBIS = 0m,
                        Orden = lineaNum
                    });
                }

                if (model.GastosAccesorios > 0)
                {
                    _context.FacturaLineas.Add(new FacturaLinea
                    {
                        FacturaId = factura.Id,
                        NumeroLinea = lineaNum++,
                        NombreItem = "Accesorios y Servicios Adicionales",
                        Descripcion = "Accesorios instalados / servicios especiales de entrega",
                        UnidadMedida = "14",
                        Cantidad = 1,
                        PrecioUnitario = model.GastosAccesorios,
                        Subtotal = model.GastosAccesorios,
                        MontoITBIS = 0m,
                        Orden = lineaNum
                    });
                }

                await _context.SaveChangesAsync();

                // 5. Actualizar Estado del Vehículo Vendido
                vehiculo.Estado = "Vendido";
                vehiculo.FacturaVentaId = factura.Id;
                vehiculo.FechaVenta = DateTime.Now;
                vehiculo.ClientePropietarioId = cliente.Id;
                vehiculo.PrecioVentaPublico = model.PrecioAcordado;

                // 5.1 Resolver Separación si existía
                if (model.SeparacionId.HasValue && model.SeparacionId.Value > 0)
                {
                    var sep = await _context.VehiculoSeparaciones.FindAsync(model.SeparacionId.Value);
                    if (sep != null && sep.Estado == "Activa")
                    {
                        sep.Estado = "AplicadaAVenta";
                        sep.FacturaVentaId = factura.Id;
                        sep.FechaResolucion = DateTime.Now;
                    }
                }

                // 5.2 Emitir Certificado de Garantía Notarial si está habilitado
                if (model.EmitirGarantia)
                {
                    try
                    {
                        var countTotal = await _context.VehiculoGarantias.CountAsync() + 1;
                        var numeroCertificado = $"GAR-{DateTime.Today:yyyyMM}-{countTotal:D4}-{Guid.NewGuid().ToString("N")[..3].ToUpper()}";
                        var cobertura = string.IsNullOrWhiteSpace(model.GarantiaCobertura) ? "Motor & Transmisión" : model.GarantiaCobertura.Trim();
                        var meses = model.GarantiaMeses > 0 ? model.GarantiaMeses : 3;
                        var km = model.GarantiaKm > 0 ? model.GarantiaKm : 5000;

                        if (!string.IsNullOrWhiteSpace(resolvedUserId))
                        {
                            var garantia = new VehiculoGarantia
                            {
                                NumeroCertificado = numeroCertificado,
                                VehiculoId = vehiculo.Id,
                                ClienteId = cliente.Id,
                                FacturaVentaId = factura.Id,
                                TipoCobertura = cobertura,
                                MesesGarantia = meses,
                                KilometrajeLimite = km,
                                KilometrajeInicial = vehiculo.Kilometraje,
                                FechaInicio = DateTime.Today,
                                FechaVencimiento = DateTime.Today.AddMonths(meses),
                                Estado = "Vigente",
                                ClausulasEspeciales = "Garantía estándar según términos de compraventa y Ley 358-05 de Protección al Consumidor.",
                                UsuarioEmisorId = resolvedUserId
                            };
                            _context.VehiculoGarantias.Add(garantia);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "No se pudo preparar garantía automática para el vehículo {VehiculoId}", vehiculo.Id);
                    }
                }

                await _context.SaveChangesAsync();

                // 6. Calcular Comisión del Vendedor
                try
                {
                    await _comisionService.CalcularParaFacturaAsync(factura.Id, string.IsNullOrWhiteSpace(resolvedUserId) ? null : resolvedUserId);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "No se pudo calcular comisión para la factura {FacturaId}", factura.Id);
                }

                // 7. Auto-generar Documentos Legales del Expediente (.docx)
                int docsGenerados = 0;
                if (model.GenerarDocumentosLegales)
                {
                    try
                    {
                        docsGenerados = await _autoDocService.GenerarDocumentosParaVehiculoAsync(
                            vehiculoId: vehiculo.Id,
                            clienteId: cliente.Id,
                            precio: subtotalVehiculo,
                            metodoPago: model.TieneFinanciamiento ? "Financiamiento" : "Contado",
                            facturaId: factura.Id,
                            usuarioId: resolvedUserId);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error al auto-generar documentos legales para vehículo {VehiculoId}", vehiculo.Id);
                    }
                }

                // 8. Timeline Event
                await _timeline.RegistrarAsync(
                    vehiculoId: vehiculo.Id,
                    tipoEvento: TipoEventoVehiculo.Venta,
                    usuarioId: resolvedUserId,
                    descripcion: $"Vehículo VENDIDO a {cliente.NombreCompleto} por RD$ {totalFactura:N2}. Factura: {factura.NumeroFactura} {(encfAsignado != null ? $"({encfAsignado})" : "")}",
                    estadoNuevo: "Vendido",
                    metadataJson: JsonSerializer.Serialize(new
                    {
                        FacturaId = factura.Id,
                        factura.NumeroFactura,
                        factura.eNCF,
                        Total = totalFactura,
                        ClienteId = cliente.Id,
                        Cliente = cliente.NombreCompleto,
                        Vendedor = nombreVendedor,
                        model.CobrarGastosLegales,
                        model.FacturarGastosLegales,
                        TotalGastosLegales = model.TotalGastosLegales,
                        model.TieneTradeIn,
                        TradeInVIN = vehiculoTradeIn?.VIN,
                        model.TieneFinanciamiento,
                        model.MontoFinanciado
                    }));

                await transaction.CommitAsync();

                var documentosCargados = await _context.VehiculoDocumentos
                    .Where(d => d.VehiculoId == vehiculo.Id)
                    .OrderByDescending(d => d.FechaSubida)
                    .ToListAsync();

                return new ResultadoCierreVentaDto
                {
                    Success = true,
                    Mensaje = "¡Venta cerrada y formalizada exitosamente!",
                    FacturaId = factura.Id,
                    NumeroFactura = factura.NumeroFactura,
                    eNCF = factura.eNCF,
                    VehiculoId = vehiculo.Id,
                    VIN = vehiculo.VIN,
                    ClienteNombre = cliente.NombreCompleto,
                    TotalVenta = totalFactura,
                    VehiculoTradeInId = vehiculoTradeIn?.Id,
                    TradeInVIN = vehiculoTradeIn?.VIN,
                    DocumentosLegalesGenerados = docsGenerados,
                    Documentos = documentosCargados
                };
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                foreach (var archivo in archivosPartePago)
                {
                    try
                    {
                        var root = Path.GetFullPath(_environment.WebRootPath) + Path.DirectorySeparatorChar;
                        var ruta = Path.GetFullPath(Path.Combine(root, archivo.TrimStart('/')));
                        if (ruta.StartsWith(root, StringComparison.OrdinalIgnoreCase) && File.Exists(ruta)) File.Delete(ruta);
                    }
                    catch (Exception cleanupError) when (cleanupError is IOException or UnauthorizedAccessException)
                    { _logger.LogWarning(cleanupError, "No se pudo retirar una foto de una venta cancelada"); }
                }
                var innerMsg = ex.InnerException != null ? $" ({ex.InnerException.Message})" : "";
                if (ex.InnerException?.InnerException != null)
                {
                    innerMsg += $" [{ex.InnerException.InnerException.Message}]";
                }
                _logger.LogError(ex, "Error al procesar el cierre de venta para el vehículo {VehiculoId}. {InnerMsg}", model.VehiculoId, innerMsg);
                return new ResultadoCierreVentaDto
                {
                    Success = false,
                    Mensaje = $"Error al procesar el cierre de venta: {ex.Message}{innerMsg}"
                };
            }
        }
    }
}
