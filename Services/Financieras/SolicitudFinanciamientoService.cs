using Facturapro.Data;
using Facturapro.Models.Entities;
using Facturapro.Models.Entities.Enums;
using Facturapro.Models.ViewModels;
using Facturapro.Services.Vehiculos;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using TipoEventoVehiculoSvc = Facturapro.Services.Vehiculos.TipoEventoVehiculo;

namespace Facturapro.Services.Financieras
{
    public interface ISolicitudFinanciamientoService
    {
        Task<(List<SolicitudFinanciamiento> Items, int Total)> ListarAsync(
            EstadoSolicitudFinanciamiento? estado = null,
            int? clienteId = null, int? financieraId = null, int? vehiculoId = null,
            DateTime? desde = null, DateTime? hasta = null,
            string? busqueda = null,
            int pagina = 1, int tamanoPagina = 20);

        Task<SolicitudFinanciamiento?> ObtenerPorIdAsync(int id, bool tracking = true);
        Task<List<SolicitudFinanciamiento>> ListarPorClienteAsync(int clienteId);
        Task<List<SolicitudFinanciamiento>> ListarPorVehiculoAsync(int vehiculoId);

        Task<SolicitudFinanciamiento> CrearAsync(SolicitudFinanciamiento solicitud, string? usuarioId);
        Task<SolicitudFinanciamiento> MarcarEnviadaAsync(int id, List<int> documentosIncluidos, string? usuarioId);
        Task MarcarEnRevisionAsync(int id, string? usuarioId);

        /// <summary>
        /// Registra la respuesta de la financiera. Si es aprobada, crea automáticamente
        /// la CuentaPorCobrar con las condiciones aprobadas. Si es rechazada, registra
        /// el motivo. No se puede modificar una solicitud ya cerrada.
        /// </summary>
        Task<(bool Ok, string? Mensaje, SolicitudFinanciamiento? Solicitud)> RegistrarRespuestaAsync(
            int id, bool aprobada,
            decimal? montoAprobado, decimal? tasaAprobada, int? plazoAprobado,
            decimal? cuotaAprobada, DateTime? fechaPrimerPago,
            string? motivoRechazo, string? usuarioId);

        Task<bool> DesistirAsync(int id, string motivo, string? usuarioId);

        Task<List<int>> DeserializarDocumentosIncluidosAsync(string? json);
        string SerializarDocumentosIncluidos(List<int> ids);

        /// <summary>Calcula la cuota mensual de referencia usando la fórmula francesa.</summary>
        decimal CalcularCuotaFrancesa(decimal principal, decimal tasaAnualPorcentaje, int plazoMeses);

        /// <summary>Calcula la cuota mensual soportando método Francés (cuota fija) o Flat.</summary>
        decimal CalcularCuota(decimal principal, decimal tasaMensualPorcentaje, int plazoMeses, string metodo = "Frances");

        /// <summary>Prepara y precarga los datos para el formulario interactivo de pre-evaluación.</summary>
        Task<PreEvaluacionFinancieraViewModel> PrepararPreEvaluacionAsync(int? vehiculoId, int? clienteId, int? financieraId);

        /// <summary>Calcula y procesa la pre-evaluación, persistiendo la solicitud o generando los enlaces de despacho.</summary>
        Task<PreEvaluacionFinancieraViewModel> ProcesarPreEvaluacionAsync(PreEvaluacionFinancieraViewModel vm, string? usuarioId);

        /// <summary>Compara las cuotas mensuales entre todas las financieras activas para el monto e inicial indicados.</summary>
        Task<List<ComparativaFinancieraDto>> ObtenerComparativaFinancierasAsync(decimal montoAFinanciar, int plazoMeses);

        /// <summary>Genera el mensaje estructurado de WhatsApp para el oficial de crédito de la financiera.</summary>
        string GenerarMensajeWhatsAppPreEvaluacion(PreEvaluacionFinancieraViewModel vm);
    }

    public class SolicitudFinanciamientoService : ISolicitudFinanciamientoService
    {
        private readonly ApplicationDbContext _context;
        private readonly IVehiculoTimelineService _timeline;

        public SolicitudFinanciamientoService(ApplicationDbContext context, IVehiculoTimelineService timeline)
        {
            _context = context;
            _timeline = timeline;
        }

        // ============================================================
        // LISTADOS
        // ============================================================

        public async Task<(List<SolicitudFinanciamiento> Items, int Total)> ListarAsync(
            EstadoSolicitudFinanciamiento? estado = null,
            int? clienteId = null, int? financieraId = null, int? vehiculoId = null,
            DateTime? desde = null, DateTime? hasta = null,
            string? busqueda = null,
            int pagina = 1, int tamanoPagina = 20)
        {
            var q = _context.SolicitudesFinanciamiento
                .Include(s => s.Cliente)
                .Include(s => s.Financiera)
                .Include(s => s.Vehiculo).ThenInclude(v => v!.Marca)
                .Include(s => s.Vehiculo).ThenInclude(v => v!.Modelo)
                .Include(s => s.Factura)
                .AsQueryable();

            if (estado.HasValue) q = q.Where(s => s.Estado == estado.Value);
            if (clienteId.HasValue) q = q.Where(s => s.ClienteId == clienteId.Value);
            if (financieraId.HasValue) q = q.Where(s => s.FinancieraId == financieraId.Value);
            if (vehiculoId.HasValue) q = q.Where(s => s.VehiculoId == vehiculoId.Value);
            if (desde.HasValue) q = q.Where(s => s.FechaSolicitud >= desde.Value);
            if (hasta.HasValue) q = q.Where(s => s.FechaSolicitud <= hasta.Value);

            if (!string.IsNullOrWhiteSpace(busqueda))
            {
                var b = busqueda.Trim().ToLower();
                q = q.Where(s =>
                    s.Cliente!.Nombre.ToLower().Contains(b) ||
                    s.Financiera!.Nombre.ToLower().Contains(b) ||
                    (s.Vehiculo != null && s.Vehiculo.VIN.ToLower().Contains(b)) ||
                    (s.Factura != null && s.Factura.NumeroFactura.ToLower().Contains(b)));
            }

            var total = await q.CountAsync();
            var items = await q
                .OrderByDescending(s => s.FechaSolicitud)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToListAsync();

            return (items, total);
        }

        public async Task<SolicitudFinanciamiento?> ObtenerPorIdAsync(int id, bool tracking = true)
        {
            var q = _context.SolicitudesFinanciamiento
                .Include(s => s.Cliente)
                .Include(s => s.Financiera)
                .Include(s => s.Vehiculo).ThenInclude(v => v!.Marca)
                .Include(s => s.Vehiculo).ThenInclude(v => v!.Modelo)
                .Include(s => s.Vehiculo).ThenInclude(v => v!.Color)
                .Include(s => s.Factura)
                .Include(s => s.CuentaPorCobrar)
                .Include(s => s.UsuarioSolicitante)
                .Include(s => s.UsuarioRespuesta)
                .AsQueryable();

            if (!tracking) q = q.AsNoTracking();

            return await q.FirstOrDefaultAsync(s => s.Id == id);
        }

        public async Task<List<SolicitudFinanciamiento>> ListarPorClienteAsync(int clienteId)
        {
            return await _context.SolicitudesFinanciamiento
                .Include(s => s.Financiera)
                .Include(s => s.Vehiculo).ThenInclude(v => v!.Modelo)
                .Where(s => s.ClienteId == clienteId)
                .OrderByDescending(s => s.FechaSolicitud)
                .ToListAsync();
        }

        public async Task<List<SolicitudFinanciamiento>> ListarPorVehiculoAsync(int vehiculoId)
        {
            return await _context.SolicitudesFinanciamiento
                .Include(s => s.Cliente)
                .Include(s => s.Financiera)
                .Where(s => s.VehiculoId == vehiculoId)
                .OrderByDescending(s => s.FechaSolicitud)
                .ToListAsync();
        }

        // ============================================================
        // WORKFLOW
        // ============================================================

        public async Task<SolicitudFinanciamiento> CrearAsync(SolicitudFinanciamiento solicitud, string? usuarioId)
        {
            solicitud.Estado = EstadoSolicitudFinanciamiento.Borrador;
            solicitud.FechaSolicitud = DateTime.Now;
            solicitud.UsuarioSolicitanteId = usuarioId;

            // Si no se proporcionó cuota, calcularla
            if (solicitud.CuotaMensual == null || solicitud.CuotaMensual == 0)
            {
                if (solicitud.TasaPropuesta.HasValue && solicitud.TasaPropuesta > 0)
                {
                    solicitud.CuotaMensual = CalcularCuotaFrancesa(
                        solicitud.MontoSolicitado,
                        solicitud.TasaPropuesta.Value,
                        solicitud.PlazoMeses);
                }
            }

            _context.SolicitudesFinanciamiento.Add(solicitud);
            await _context.SaveChangesAsync();

            // Evento en el expediente del vehículo
            if (solicitud.VehiculoId > 0)
            {
                await _timeline.RegistrarAsync(
                    solicitud.VehiculoId,
                    TipoEventoVehiculoSvc.SolicitudFinanciamientoCreada,
                    usuarioId ?? string.Empty,
                    descripcion: $"Solicitud de financiamiento #{solicitud.Id:D6} creada en estado Borrador.",
                    metadataJson: JsonSerializer.Serialize(new
                    {
                        solicitudId = solicitud.Id,
                        clienteId = solicitud.ClienteId,
                        financieraId = solicitud.FinancieraId,
                        monto = solicitud.MontoSolicitado,
                        plazo = solicitud.PlazoMeses,
                        estado = "Borrador"
                    }));
            }

            return solicitud;
        }

        public async Task<SolicitudFinanciamiento> MarcarEnviadaAsync(int id, List<int> documentosIncluidos, string? usuarioId)
        {
            var s = await _context.SolicitudesFinanciamiento.FindAsync(id)
                ?? throw new InvalidOperationException($"Solicitud {id} no encontrada.");

            if (s.Estado != EstadoSolicitudFinanciamiento.Borrador &&
                s.Estado != EstadoSolicitudFinanciamiento.Enviada)
                throw new InvalidOperationException($"Solo se puede enviar una solicitud en estado Borrador. Estado actual: {s.Estado}.");

            s.Estado = EstadoSolicitudFinanciamiento.Enviada;
            s.FechaEnvio = DateTime.Now;
            s.DocumentosIncluidosJson = SerializarDocumentosIncluidos(documentosIncluidos);

            await _context.SaveChangesAsync();

            // Evento en el expediente del vehículo
            if (s.VehiculoId > 0)
            {
                await _timeline.RegistrarAsync(
                    s.VehiculoId,
                    TipoEventoVehiculoSvc.SolicitudFinanciamientoEnviada,
                    usuarioId ?? string.Empty,
                    descripcion: $"Solicitud #{s.Id:D6} enviada a la financiera con {documentosIncluidos.Count} documento(s) adjunto(s).",
                    estadoAnterior: "Borrador",
                    estadoNuevo: "Enviada",
                    metadataJson: JsonSerializer.Serialize(new
                    {
                        solicitudId = s.Id,
                        clienteId = s.ClienteId,
                        financieraId = s.FinancieraId,
                        documentosIncluidos = documentosIncluidos.Count
                    }));
            }

            return s;
        }

        public async Task MarcarEnRevisionAsync(int id, string? usuarioId)
        {
            var s = await _context.SolicitudesFinanciamiento.FindAsync(id);
            if (s == null) return;
            if (s.Estado == EstadoSolicitudFinanciamiento.Enviada)
            {
                s.Estado = EstadoSolicitudFinanciamiento.EnRevision;
                await _context.SaveChangesAsync();
            }
        }

        public async Task<(bool Ok, string? Mensaje, SolicitudFinanciamiento? Solicitud)> RegistrarRespuestaAsync(
            int id, bool aprobada,
            decimal? montoAprobado, decimal? tasaAprobada, int? plazoAprobado,
            decimal? cuotaAprobada, DateTime? fechaPrimerPago,
            string? motivoRechazo, string? usuarioId)
        {
            var s = await _context.SolicitudesFinanciamiento
                .Include(x => x.Factura)
                .Include(x => x.Cliente)
                .Include(x => x.Vehiculo)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (s == null) return (false, "Solicitud no encontrada.", null);
            if (s.EstaCerrada) return (false, $"La solicitud ya está cerrada (estado: {s.Estado}).", null);

            s.FechaRespuesta = DateTime.Now;
            s.UsuarioRespuestaId = usuarioId;
            s.Estado = aprobada ? EstadoSolicitudFinanciamiento.Aprobada : EstadoSolicitudFinanciamiento.Rechazada;

            if (aprobada)
            {
                s.MontoAprobado = montoAprobado ?? s.MontoSolicitado;
                s.TasaAprobada = tasaAprobada ?? s.TasaPropuesta;
                s.PlazoAprobado = plazoAprobado ?? s.PlazoMeses;
                s.CuotaAprobada = cuotaAprobada ?? s.CuotaMensual;
                s.FechaPrimerPago = fechaPrimerPago;

                // Crear CuentaPorCobrar automáticamente
                if (s.FacturaId.HasValue)
                {
                    var factura = s.Factura ?? await _context.Facturas.FindAsync(s.FacturaId.Value);
                    if (factura != null)
                    {
                        // Verificar que no exista ya una CxC para esta factura
                        var cxcExistente = await _context.CuentasPorCobrar
                            .FirstOrDefaultAsync(c => c.FacturaId == factura.Id);
                        if (cxcExistente == null)
                        {
                            var cxc = new CuentaPorCobrar
                            {
                                FacturaId = factura.Id,
                                ClienteId = factura.ClienteId,
                                NumeroFactura = factura.NumeroFactura,
                                MontoOriginal = s.MontoAprobado!.Value,
                                MontoPagado = 0,
                                FechaEmision = DateTime.Now,
                                FechaVencimiento = (fechaPrimerPago ?? DateTime.Now.AddMonths(1)),
                                Estado = "Pendiente",
                                Notas = $"Generada automáticamente por aprobación de Solicitud de Financiamiento #{s.Id} con {s.Financiera?.Nombre ?? "N/A"}."
                            };
                            _context.CuentasPorCobrar.Add(cxc);
                            await _context.SaveChangesAsync();

                            s.CuentaPorCobrarId = cxc.Id;
                        }
                        else
                        {
                            // Reutilizar la CxC existente
                            s.CuentaPorCobrarId = cxcExistente.Id;
                            cxcExistente.MontoOriginal = s.MontoAprobado.Value;
                            cxcExistente.Estado = "Pendiente";
                        }
                    }
                }

                await _context.SaveChangesAsync();

                // Evento en el expediente del vehículo
                if (s.VehiculoId > 0)
                {
                    await _timeline.RegistrarAsync(
                        s.VehiculoId,
                        TipoEventoVehiculoSvc.SolicitudFinanciamientoAprobada,
                        usuarioId ?? string.Empty,
                        descripcion: $"Solicitud #{s.Id:D6} APROBADA. Monto: {s.MontoAprobado:C2} a {s.PlazoAprobado} meses · Cuota: {s.CuotaAprobada:C2}/mes.",
                        estadoAnterior: "Enviada",
                        estadoNuevo: "Aprobada",
                        metadataJson: JsonSerializer.Serialize(new
                        {
                            solicitudId = s.Id,
                            clienteId = s.ClienteId,
                            financieraId = s.FinancieraId,
                            montoAprobado = s.MontoAprobado,
                            tasaAprobada = s.TasaAprobada,
                            plazoAprobado = s.PlazoAprobado,
                            cuotaAprobada = s.CuotaAprobada,
                            cuentaPorCobrarId = s.CuentaPorCobrarId
                        }));
                }

                return (true, "Solicitud aprobada y CxC generada.", s);
            }
            else
            {
                s.MotivoRechazo = motivoRechazo;
                await _context.SaveChangesAsync();

                // Evento en el expediente del vehículo
                if (s.VehiculoId > 0)
                {
                    await _timeline.RegistrarAsync(
                        s.VehiculoId,
                        TipoEventoVehiculoSvc.SolicitudFinanciamientoRechazada,
                        usuarioId ?? string.Empty,
                        descripcion: $"Solicitud #{s.Id:D6} RECHAZADA. Motivo: {motivoRechazo ?? "(no especificado)"}",
                        estadoAnterior: "Enviada",
                        estadoNuevo: "Rechazada",
                        metadataJson: JsonSerializer.Serialize(new
                        {
                            solicitudId = s.Id,
                            clienteId = s.ClienteId,
                            financieraId = s.FinancieraId,
                            motivoRechazo
                        }));
                }

                return (true, "Rechazo registrado.", s);
            }
        }

        public async Task<bool> DesistirAsync(int id, string motivo, string? usuarioId)
        {
            var s = await _context.SolicitudesFinanciamiento.FindAsync(id);
            if (s == null) return false;
            if (s.EstaCerrada) return false;

            s.Estado = EstadoSolicitudFinanciamiento.Desistida;
            s.MotivoRechazo = $"DESISTIMIENTO: {motivo}";
            s.FechaRespuesta = DateTime.Now;
            s.UsuarioRespuestaId = usuarioId;
            await _context.SaveChangesAsync();

            // Evento en el expediente del vehículo
            if (s.VehiculoId > 0)
            {
                await _timeline.RegistrarAsync(
                    s.VehiculoId,
                    TipoEventoVehiculoSvc.SolicitudFinanciamientoDesistida,
                    usuarioId ?? string.Empty,
                    descripcion: $"Solicitud #{s.Id:D6} desistida. Motivo: {motivo}",
                    estadoAnterior: s.Estado.ToString(),
                    estadoNuevo: "Desistida",
                    metadataJson: JsonSerializer.Serialize(new
                    {
                        solicitudId = s.Id,
                        clienteId = s.ClienteId,
                        financieraId = s.FinancieraId,
                        motivo
                    }));
            }

            return true;
        }

        // ============================================================
        // UTILIDADES
        // ============================================================

        public Task<List<int>> DeserializarDocumentosIncluidosAsync(string? json)
        {
            if (string.IsNullOrWhiteSpace(json)) return Task.FromResult(new List<int>());
            try
            {
                var list = JsonSerializer.Deserialize<List<int>>(json) ?? new List<int>();
                return Task.FromResult(list);
            }
            catch
            {
                return Task.FromResult(new List<int>());
            }
        }

        public string SerializarDocumentosIncluidos(List<int> ids)
        {
            return JsonSerializer.Serialize(ids);
        }

        public decimal CalcularCuotaFrancesa(decimal principal, decimal tasaAnualPorcentaje, int plazoMeses)
        {
            if (plazoMeses <= 0) return 0;
            if (tasaAnualPorcentaje <= 0) return Math.Round(principal / plazoMeses, 2);

            var i = (double)(tasaAnualPorcentaje / 100m / 12m);
            var n = plazoMeses;
            var p = (double)principal;
            var cuota = p * (i * Math.Pow(1 + i, n)) / (Math.Pow(1 + i, n) - 1);
            return Math.Round((decimal)cuota, 2);
        }

        public decimal CalcularCuota(decimal principal, decimal tasaMensualPorcentaje, int plazoMeses, string metodo = "Frances")
        {
            if (plazoMeses <= 0 || principal <= 0) return 0;
            if (tasaMensualPorcentaje <= 0) return Math.Round(principal / plazoMeses, 2);

            if (metodo.Equals("Flat", StringComparison.OrdinalIgnoreCase))
            {
                var interesMensual = principal * (tasaMensualPorcentaje / 100m);
                var capitalMensual = principal / plazoMeses;
                return Math.Round(capitalMensual + interesMensual, 2);
            }
            else
            {
                // Fórmula Francesa usando tasa mensual directa: i = tasaMensual / 100
                var i = (double)(tasaMensualPorcentaje / 100m);
                var n = plazoMeses;
                var p = (double)principal;
                var cuota = p * (i * Math.Pow(1 + i, n)) / (Math.Pow(1 + i, n) - 1);
                return Math.Round((decimal)cuota, 2);
            }
        }

        public async Task<PreEvaluacionFinancieraViewModel> PrepararPreEvaluacionAsync(int? vehiculoId, int? clienteId, int? financieraId)
        {
            var vm = new PreEvaluacionFinancieraViewModel();

            var financieras = await _context.Financieras
                .Where(f => f.Activo)
                .OrderBy(f => f.Nombre)
                .ToListAsync();

            vm.FinancierasList = financieras.Select(f => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
            {
                Value = f.Id.ToString(),
                Text = $"{f.Nombre} (Tasa: {f.TasaInteresMensualPorDefecto:N2}%/mes - Max {f.PlazoMaximoMesesPorDefecto}m)"
            }).ToList();

            vm.VehiculosDisponibles = await _context.Vehiculos
                .Include(v => v.Marca)
                .Include(v => v.Modelo)
                .Where(v => v.Activo && v.Estado != "Vendido")
                .OrderBy(v => v.Marca!.Nombre)
                .ToListAsync();

            var clientes = await _context.Clientes
                .Where(c => c.Activo)
                .OrderBy(c => c.Nombre)
                .ToListAsync();

            vm.ClientesList = clientes.Select(c => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
            {
                Value = c.Id.ToString(),
                Text = $"{c.NombreCompleto} (Doc: {c.RNC ?? c.NIF ?? "Sin Doc"})"
            }).ToList();

            // Precargar datos del vehículo si fue proporcionado
            if (vehiculoId.HasValue && vehiculoId.Value > 0)
            {
                var v = vm.VehiculosDisponibles.FirstOrDefault(x => x.Id == vehiculoId.Value);
                if (v != null)
                {
                    vm.VehiculoId = v.Id;
                    vm.VehiculoDescripcion = $"{v.Marca?.Nombre} {v.Modelo?.Nombre} {v.Anio}";
                    vm.VIN = v.VIN;
                    vm.Anio = v.Anio;
                    vm.PrecioVehiculo = v.PrecioVentaPublico ?? v.PrecioCompra ?? 900000m;
                    vm.MontoInicial = Math.Round(vm.PrecioVehiculo * 0.20m, 2); // 20% sugerido
                }
            }

            // Precargar datos del cliente si fue proporcionado
            if (clienteId.HasValue && clienteId.Value > 0)
            {
                var c = clientes.FirstOrDefault(x => x.Id == clienteId.Value);
                if (c != null)
                {
                    vm.ClienteId = c.Id;
                    vm.NombreCliente = c.NombreCompleto;
                    vm.CedulaRnc = c.RNC ?? c.NIF;
                    vm.TelefonoWhatsapp = c.Telefono ?? string.Empty;
                    vm.Email = c.Email;
                }
            }

            // Precargar financiera
            var fin = financieras.FirstOrDefault(f => f.Id == (financieraId ?? 0)) ?? financieras.FirstOrDefault();
            if (fin != null)
            {
                vm.FinancieraId = fin.Id;
                vm.NombreFinanciera = fin.Nombre;
                vm.TasaInteresMensual = fin.TasaInteresMensualPorDefecto > 0 ? fin.TasaInteresMensualPorDefecto : 1.30m;
                vm.PlazoMeses = fin.PlazoMaximoMesesPorDefecto > 0 ? fin.PlazoMaximoMesesPorDefecto : 48;
            }

            // Calcular cuota inicial estimada
            vm.CuotaMensualEstimada = CalcularCuota(vm.MontoAFinanciar, vm.TasaInteresMensual, vm.PlazoMeses, vm.MetodoCalculo);

            // Generar comparativa con todas las financieras aliadas
            vm.ComparativaFinancieras = await ObtenerComparativaFinancierasAsync(vm.MontoAFinanciar, vm.PlazoMeses);

            return vm;
        }

        public async Task<PreEvaluacionFinancieraViewModel> ProcesarPreEvaluacionAsync(PreEvaluacionFinancieraViewModel vm, string? usuarioId)
        {
            // Recalcular valores financieros
            vm.CuotaMensualEstimada = CalcularCuota(vm.MontoAFinanciar, vm.TasaInteresMensual, vm.PlazoMeses, vm.MetodoCalculo);

            var financiera = await _context.Financieras.FirstOrDefaultAsync(f => f.Id == vm.FinancieraId);
            vm.NombreFinanciera = financiera?.Nombre ?? "Financiera Aliada";

            // Si el cliente no está en la base de datos o se especificó crear/asociar
            if (!vm.ClienteId.HasValue || vm.ClienteId.Value <= 0)
            {
                var nuevoCliente = new Cliente
                {
                    Nombre = vm.NombreCliente,
                    RNC = vm.CedulaRnc,
                    NIF = vm.CedulaRnc,
                    Telefono = vm.TelefonoWhatsapp,
                    Email = vm.Email,
                    TipoCliente = 1,
                    FechaAlta = DateTime.Now,
                    Activo = true
                };
                _context.Clientes.Add(nuevoCliente);
                await _context.SaveChangesAsync();
                vm.ClienteId = nuevoCliente.Id;
            }

            // Crear registro formal de Solicitud de Financiamiento (en estado Enviada para pre-evaluación)
            var solicitud = new SolicitudFinanciamiento
            {
                ClienteId = vm.ClienteId.Value,
                VehiculoId = vm.VehiculoId ?? (await _context.Vehiculos.Select(x => x.Id).FirstOrDefaultAsync()),
                FinancieraId = vm.FinancieraId,
                PrecioVehiculo = vm.PrecioVehiculo,
                MontoInicial = vm.MontoInicial,
                PorcentajeInicial = vm.PorcentajeInicial,
                MontoSolicitado = vm.MontoAFinanciar,
                PlazoMeses = vm.PlazoMeses,
                TasaInteresMensual = vm.TasaInteresMensual,
                TasaPropuesta = vm.TasaInteresAnual,
                CuotaMensual = vm.CuotaMensualEstimada,
                IngresosMensualesCliente = vm.IngresosMensuales,
                LugarTrabajoCliente = vm.LugarTrabajo,
                EsPreEvaluacion = true,
                Estado = EstadoSolicitudFinanciamiento.Enviada,
                FechaSolicitud = DateTime.Now,
                FechaEnvio = DateTime.Now,
                UsuarioSolicitanteId = usuarioId,
                Observaciones = $"Pre-Evaluación Crediticia: {vm.Observaciones} | Viabilidad: {vm.CalificacionViabilidad} (DTI: {vm.RelacionCuotaIngreso}%)"
            };

            _context.SolicitudesFinanciamiento.Add(solicitud);
            await _context.SaveChangesAsync();
            vm.SolicitudIdCreada = solicitud.Id;

            // Registrar en Timeline del vehículo
            if (solicitud.VehiculoId > 0)
            {
                await _timeline.RegistrarAsync(
                    vehiculoId: solicitud.VehiculoId,
                    tipoEvento: TipoEventoVehiculoSvc.Nota,
                    usuarioId: usuarioId ?? string.Empty,
                    descripcion: $"Pre-evaluación financiera enviada a {vm.NombreFinanciera} para cliente {vm.NombreCliente}. Monto: RD$ {vm.MontoAFinanciar:N2} a {vm.PlazoMeses}m (Cuota est: RD$ {vm.CuotaMensualEstimada:N2}).");
            }

            // Generar enlace de WhatsApp para el oficial de la financiera o para el cliente
            var telefonoDestino = financiera?.TelefonoContacto ?? financiera?.Telefono ?? vm.TelefonoWhatsapp;
            var mensajeTexto = GenerarMensajeWhatsAppPreEvaluacion(vm);
            vm.EnlaceWhatsAppGenerado = GenerarEnlaceWhatsApp(telefonoDestino, mensajeTexto);

            // Cargar comparativa
            vm.ComparativaFinancieras = await ObtenerComparativaFinancierasAsync(vm.MontoAFinanciar, vm.PlazoMeses);

            return vm;
        }

        public async Task<List<ComparativaFinancieraDto>> ObtenerComparativaFinancierasAsync(decimal montoAFinanciar, int plazoMeses)
        {
            var financieras = await _context.Financieras
                .Where(f => f.Activo)
                .OrderBy(f => f.TasaInteresMensualPorDefecto)
                .ToListAsync();

            var resultado = new List<ComparativaFinancieraDto>();

            foreach (var f in financieras)
            {
                var tasaM = f.TasaInteresMensualPorDefecto > 0 ? f.TasaInteresMensualPorDefecto : 1.30m;
                var plazo = (plazoMeses > 0 && plazoMeses <= f.PlazoMaximoMesesPorDefecto) ? plazoMeses : (f.PlazoMaximoMesesPorDefecto > 0 ? f.PlazoMaximoMesesPorDefecto : 48);
                var cuota = CalcularCuota(montoAFinanciar, tasaM, plazo, "Frances");

                resultado.Add(new ComparativaFinancieraDto
                {
                    FinancieraId = f.Id,
                    NombreFinanciera = f.Nombre,
                    Contacto = f.Contacto,
                    TelefonoContacto = f.TelefonoContacto ?? f.Telefono,
                    EmailContacto = f.EmailContacto ?? f.Email,
                    TasaMensual = tasaM,
                    PlazoMaximoMeses = plazo,
                    PorcentajeMaximoFinanciamiento = f.PorcentajeFinanciamientoMaximo,
                    CuotaMensualCalculada = cuota
                });
            }

            return resultado;
        }

        public string GenerarMensajeWhatsAppPreEvaluacion(PreEvaluacionFinancieraViewModel vm)
        {
            var vehiculoDesc = !string.IsNullOrEmpty(vm.VehiculoDescripcion)
                ? vm.VehiculoDescripcion
                : "Vehículo en Inventario";

            return $"📋 *PRE-EVALUACIÓN DE FINANCIAMIENTO VEHICULAR* 🚗\n" +
                   $"*AutoDealer Pro* &mdash; Solicitud para *{vm.NombreFinanciera}*\n" +
                   $"----------------------------------------\n" +
                   $"👤 *CLIENTE:* {vm.NombreCliente}\n" +
                   $"📄 *Cédula/RNC:* {vm.CedulaRnc ?? "Por verificar"}\n" +
                   $"📱 *Teléfono:* {vm.TelefonoWhatsapp}\n" +
                   $"💼 *Ingresos Declarados:* RD$ {(vm.IngresosMensuales ?? 0):N2} / mes\n" +
                   $"🏢 *Empresa / Ocupación:* {vm.LugarTrabajo ?? "No especificado"}\n\n" +
                   $"🚘 *VEHÍCULO:* {vehiculoDesc}\n" +
                   $"🔢 *VIN:* {vm.VIN ?? "N/D"}\n" +
                   $"💰 *Precio de Venta:* RD$ {vm.PrecioVehiculo:N2}\n" +
                   $"💵 *Inicial Aportado:* RD$ {vm.MontoInicial:N2} ({vm.PorcentajeInicial:N1}%)\n" +
                   $"💳 *MONTO A FINANCIAR:* RD$ {vm.MontoAFinanciar:N2} ({vm.PorcentajeFinanciado:N1}%)\n\n" +
                   $"📊 *CONDICIONES SOLICITADAS:*\n" +
                   $"⏱️ *Plazo:* {vm.PlazoMeses} Meses\n" +
                   $"📈 *Tasa Propuesta:* {vm.TasaInteresMensual:N2}% mensual ({vm.TasaInteresAnual:N2}% anual)\n" +
                   $"🏷️ *CUOTA ESTIMADA:* RD$ {vm.CuotaMensualEstimada:N2} / mes\n" +
                   $"🎯 *Relación Cuota/Ingreso:* {vm.RelacionCuotaIngreso:N1}%\n\n" +
                   $"¿Favor evaluar y confirmar pre-aprobación del cliente? Muchas gracias.";
        }

        private string GenerarEnlaceWhatsApp(string telefono, string mensaje)
        {
            if (string.IsNullOrWhiteSpace(telefono)) return string.Empty;
            var cleanPhone = System.Text.RegularExpressions.Regex.Replace(telefono, @"[^\d]", "");
            if (!cleanPhone.StartsWith("1") && cleanPhone.Length == 10) cleanPhone = "1" + cleanPhone;
            var enc = Uri.EscapeDataString(mensaje ?? string.Empty);
            return $"https://wa.me/{cleanPhone}?text={enc}";
        }
    }
}
