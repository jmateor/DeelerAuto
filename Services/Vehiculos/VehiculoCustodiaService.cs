using Facturapro.Data;
using Facturapro.Models.Entities;
using Facturapro.Models.Entities.Enums;
using Facturapro.Models.ViewModels;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Services.Vehiculos
{
    public class VehiculoCustodiaService : IVehiculoCustodiaService
    {
        private readonly ApplicationDbContext _context;
        private readonly IVehiculoTimelineService _timeline;
        private readonly IVehiculoProductoSyncService _syncService;
        private readonly IWebHostEnvironment _env;

        public VehiculoCustodiaService(
            ApplicationDbContext context,
            IVehiculoTimelineService timeline,
            IVehiculoProductoSyncService syncService,
            IWebHostEnvironment env)
        {
            _context = context;
            _timeline = timeline;
            _syncService = syncService;
            _env = env;
        }

        public async Task<CustodiaDashboardViewModel> ObtenerDashboardAsync(int? financieraId, int? almacenId, string? estado, string? busqueda)
        {
            var query = _context.VehiculoCustodiaRegistros
                .Include(c => c.Vehiculo!).ThenInclude(v => v.Marca)
                .Include(c => c.Vehiculo!).ThenInclude(v => v.Modelo)
                .Include(c => c.Vehiculo!).ThenInclude(v => v.Color)
                .Include(c => c.Financiera)
                .Include(c => c.Almacen)
                .AsQueryable();

            if (financieraId.HasValue)
                query = query.Where(c => c.FinancieraId == financieraId.Value);

            if (almacenId.HasValue)
                query = query.Where(c => c.AlmacenId == almacenId.Value);

            if (!string.IsNullOrWhiteSpace(busqueda))
            {
                var term = busqueda.Trim().ToLower();
                query = query.Where(c =>
                    c.Vehiculo!.VIN.ToLower().Contains(term) ||
                    (c.Vehiculo.Placa != null && c.Vehiculo.Placa.ToLower().Contains(term)) ||
                    c.ClienteDeudorNombre.ToLower().Contains(term) ||
                    (c.NumeroCasoExpediente != null && c.NumeroCasoExpediente.ToLower().Contains(term)) ||
                    c.Financiera!.Nombre.ToLower().Contains(term));
            }

            var todos = await query.OrderByDescending(c => c.FechaIngreso).ToListAsync();

            // Calcular estados dinámicos si están en custodia activa
            var hoy = DateTime.Now.Date;
            foreach (var item in todos)
            {
                if (item.EstadoCustodia == "EnCustodia" || item.EstadoCustodia == "PorVencer" || item.EstadoCustodia == "VencidoListoParaVenta")
                {
                    if (hoy > item.FechaVencimientoGracia.Date)
                        item.EstadoCustodia = "VencidoListoParaVenta";
                    else if ((item.FechaVencimientoGracia.Date - hoy).TotalDays <= 5)
                        item.EstadoCustodia = "PorVencer";
                    else
                        item.EstadoCustodia = "EnCustodia";
                }
            }

            // Filtrar por estado si se solicita
            var filtrados = todos;
            if (!string.IsNullOrWhiteSpace(estado) && estado != "Todos")
            {
                filtrados = todos.Where(c => c.EstadoCustodia.Equals(estado, StringComparison.OrdinalIgnoreCase)).ToList();
            }

            var vm = new CustodiaDashboardViewModel
            {
                Registros = filtrados,
                TotalEnCustodia = todos.Count(c => c.EstadoCustodia == "EnCustodia" || c.EstadoCustodia == "PorVencer" || c.EstadoCustodia == "VencidoListoParaVenta"),
                TotalVigentes = todos.Count(c => c.EstadoCustodia == "EnCustodia"),
                TotalPorVencer = todos.Count(c => c.EstadoCustodia == "PorVencer"),
                TotalVencidos = todos.Count(c => c.EstadoCustodia == "VencidoListoParaVenta"),
                TotalDevueltos = todos.Count(c => c.EstadoCustodia == "DevueltoACliente"),
                TotalPasadosAVenta = todos.Count(c => c.EstadoCustodia == "ComercializadoEnVenta"),
                FinancieraIdFiltro = financieraId,
                AlmacenIdFiltro = almacenId,
                EstadoFiltro = estado,
                Busqueda = busqueda,
                Financieras = await _context.Financieras.Where(f => f.Activo).OrderBy(f => f.Nombre).ToListAsync(),
                Almacenes = await _context.Almacenes.Where(a => a.Activo).OrderBy(a => a.Nombre).ToListAsync()
            };

            return vm;
        }

        public async Task<VehiculoCustodiaRegistro?> ObtenerPorIdAsync(int id)
        {
            return await _context.VehiculoCustodiaRegistros
                .Include(c => c.Vehiculo!).ThenInclude(v => v.Marca)
                .Include(c => c.Vehiculo!).ThenInclude(v => v.Modelo)
                .Include(c => c.Vehiculo!).ThenInclude(v => v.Color)
                .Include(c => c.Vehiculo!).ThenInclude(v => v.Fotos)
                .Include(c => c.Financiera)
                .Include(c => c.Almacen)
                .FirstOrDefaultAsync(c => c.Id == id);
        }

        public async Task<VehiculoCustodiaRegistro> RegistrarRecepcionCustodiaAsync(CustodiaRecepcionViewModel model, string userId)
        {
            var errorFotos = model.FotosCondicion().Validar().FirstOrDefault();
            if (errorFotos.Error != null) throw new InvalidOperationException(errorFotos.Error);
            var vinLimpio = model.VIN.Trim().ToUpperInvariant();

            // 1. Buscar o crear el Vehículo
            var vehiculo = await _context.Vehiculos.FirstOrDefaultAsync(v => v.VIN == vinLimpio);

            if (vehiculo == null)
            {
                // Obtener una sucursal activa
                var almacen = await _context.Almacenes.FindAsync(model.AlmacenId);
                var sucursalId = almacen?.SucursalId ?? (await _context.Sucursales.Select(s => s.Id).FirstOrDefaultAsync());

                vehiculo = new Vehiculo
                {
                    VIN = vinLimpio,
                    Placa = model.Placa?.Trim().ToUpperInvariant(),
                    MarcaId = model.MarcaId,
                    ModeloId = model.ModeloId,
                    Anio = model.Anio,
                    ColorId = model.ColorId,
                    Transmision = model.Transmision,
                    Combustible = model.Combustible,
                    Kilometraje = model.Kilometraje,
                    Condicion = "Usado",
                    Origen = "IncautadoFinanciera",
                    Estado = "EnCustodia",
                    SucursalId = sucursalId,
                    AlmacenId = model.AlmacenId,
                    Fila = model.Fila,
                    Posicion = model.Posicion,
                    FechaIngreso = model.FechaIngreso,
                    FechaLiberacionEstimada = model.FechaVencimientoGracia,
                    UsuarioRecibioId = userId,
                    NotasGenerales = $"Vehículo ingresado en custodia por {model.ClienteDeudorNombre}. Caso: {model.NumeroCasoExpediente}"
                };

                _context.Vehiculos.Add(vehiculo);
                await _context.SaveChangesAsync();
            }
            else
            {
                // Actualizar estado a custodia y ubicación
                vehiculo.Estado = "EnCustodia";
                vehiculo.AlmacenId = model.AlmacenId;
                vehiculo.Fila = model.Fila;
                vehiculo.Posicion = model.Posicion;
                vehiculo.FechaLiberacionEstimada = model.FechaVencimientoGracia;
                if (!string.IsNullOrEmpty(model.Placa)) vehiculo.Placa = model.Placa.Trim().ToUpperInvariant();
                vehiculo.Kilometraje = model.Kilometraje;
                await _context.SaveChangesAsync();
            }

            // 2. Subida de Fotografías guiadas
            var uploadsDir = Path.Combine(_env.WebRootPath, "uploads", "custodia", vehiculo.Id.ToString());
            if (!Directory.Exists(uploadsDir))
                Directory.CreateDirectory(uploadsDir);

            async Task<string?> GuardarFotoAsync(IFormFile? file, string tipoFoto)
            {
                if (file == null || file.Length == 0) return null;
                var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
                var nombreArchivo = $"{tipoFoto}_{Guid.NewGuid():N}{ext}";
                var rutaFisica = Path.Combine(uploadsDir, nombreArchivo);

                using (var stream = new FileStream(rutaFisica, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                var rutaRelativa = $"/uploads/custodia/{vehiculo.Id}/{nombreArchivo}";

                // También agregar a VehiculoFoto para el expediente
                var fotoExpediente = new VehiculoFoto
                {
                    VehiculoId = vehiculo.Id,
                    RutaArchivo = rutaRelativa,
                    NombreOriginal = file.FileName,
                    TipoMime = file.ContentType,
                    TamanoBytes = file.Length,
                    Descripcion = $"Custodia - {tipoFoto}",
                    SubidoPorId = userId
                };
                _context.VehiculoFotos.Add(fotoExpediente);

                return rutaRelativa;
            }

            var fotoFrente = await GuardarFotoAsync(model.FotoExteriorFrenteFile, "Frente");
            var fotoTrasera = await GuardarFotoAsync(model.FotoExteriorTraseraFile, "Trasera");
            var fotoLatIzq = await GuardarFotoAsync(model.FotoExteriorLateralIzqFile, "Lateral_Izq");
            var fotoLatDer = await GuardarFotoAsync(model.FotoExteriorLateralDerFile, "Lateral_Der");
            var fotoTablero = await GuardarFotoAsync(model.FotoInteriorTableroFile, "Interior_Tablero");
            var fotoAsientos = await GuardarFotoAsync(model.FotoInteriorAsientosFile, "Interior_Asientos");
            var fotoMotor = await GuardarFotoAsync(model.FotoMotorFile, "Motor");
            var fotoActa = await GuardarFotoAsync(model.FotoActaIncautacionFile, "Acta_Incautacion");

            // 3. Crear el registro de custodia
            var registro = new VehiculoCustodiaRegistro
            {
                VehiculoId = vehiculo.Id,
                FinancieraId = model.FinancieraId,
                NumeroCasoExpediente = model.NumeroCasoExpediente,
                ClienteDeudorNombre = model.ClienteDeudorNombre,
                ClienteDeudorRncCedula = model.ClienteDeudorRncCedula,
                ClienteDeudorTelefono = model.ClienteDeudorTelefono,
                FechaIngreso = model.FechaIngreso,
                FechaVencimientoGracia = model.FechaVencimientoGracia,
                EstadoCustodia = "EnCustodia",
                MotorEnciende = model.MotorEnciende,
                CondicionMecanica = model.CondicionMecanica,
                NivelCombustible = model.NivelCombustible,
                KilometrajeEntrada = model.Kilometraje,
                TieneLlaveOriginal = model.TieneLlaveOriginal,
                TieneCopiaLlave = model.TieneCopiaLlave,
                TieneMatriculaOriginal = model.TieneMatriculaOriginal,
                TieneMarbeteAlDia = model.TieneMarbeteAlDia,
                TieneSeguroVigente = model.TieneSeguroVigente,
                TarifaDiariaParqueo = model.TarifaDiariaParqueo,
                AlmacenId = model.AlmacenId,
                Fila = model.Fila,
                Posicion = model.Posicion,
                FotoExteriorFrente = fotoFrente,
                FotoExteriorTrasera = fotoTrasera,
                FotoExteriorLateralIzq = fotoLatIzq,
                FotoExteriorLateralDer = fotoLatDer,
                FotoInteriorTablero = fotoTablero,
                FotoInteriorAsientos = fotoAsientos,
                FotoMotor = fotoMotor,
                FotoActaIncautacion = fotoActa,
                ObservacionesRecepcion = model.ObservacionesRecepcion,
                UsuarioRecibioId = userId
            };

            _context.VehiculoCustodiaRegistros.Add(registro);
            await _context.SaveChangesAsync();

            // 4. Registrar evento en Timeline
            var financiera = await _context.Financieras.FindAsync(model.FinancieraId);
            var estadoMotorStr = model.MotorEnciende ? "Motor enciende" : "Motor NO enciende";
            await _timeline.RegistrarAsync(
                vehiculo.Id,
                TipoEventoVehiculo.IngresoPatio,
                $"Ingreso a Custodia por Financiera {financiera?.Nombre ?? "Aliada"}. Deudor: {model.ClienteDeudorNombre}. Vence plazo: {model.FechaVencimientoGracia:dd/MM/yyyy}. {estadoMotorStr}. Ubicación: Fila {model.Fila ?? "-"}, Pos {model.Posicion ?? "-"}",
                userId
            );

            return registro;
        }

        public async Task<bool> PasarAVentaAsync(int custodiaId, decimal precioVenta, decimal? precioCompra, string userId)
        {
            var custodia = await _context.VehiculoCustodiaRegistros
                .Include(c => c.Vehiculo)
                .Include(c => c.Financiera)
                .FirstOrDefaultAsync(c => c.Id == custodiaId);

            if (custodia == null || custodia.Vehiculo == null) return false;

            custodia.EstadoCustodia = "ComercializadoEnVenta";
            custodia.FechaLiberacionReal = DateTime.Now;
            custodia.UsuarioLiberoId = userId;
            custodia.ObservacionesLiberacion = $"Pase automático a venta por vencimiento del plazo de gracia ({custodia.FechaVencimientoGracia:dd/MM/yyyy}) sin pago del deudor.";

            var vehiculo = custodia.Vehiculo;
            vehiculo.Estado = "Disponible";
            vehiculo.PrecioVentaPublico = precioVenta;
            if (precioCompra.HasValue && precioCompra.Value > 0)
                vehiculo.PrecioCompra = precioCompra.Value;

            await _context.SaveChangesAsync();

            // Sincronizar producto espejo para POS e inventario
            await _syncService.SincronizarProductoEspejoAsync(vehiculo.Id);

            // Registrar en Timeline
            await _timeline.RegistrarAsync(
                vehiculo.Id,
                TipoEventoVehiculo.CambioEstado,
                $"Vehículo reposeído de Financiera {custodia.Financiera?.Nombre} pasó a VENTA en el dealer tras vencer el plazo de gracia. Precio de venta fijado en RD$ {precioVenta:N2}.",
                userId
            );

            return true;
        }

        public async Task<bool> RegistrarDevolucionAsync(int custodiaId, string? observaciones, string userId)
        {
            var custodia = await _context.VehiculoCustodiaRegistros
                .Include(c => c.Vehiculo)
                .Include(c => c.Financiera)
                .FirstOrDefaultAsync(c => c.Id == custodiaId);

            if (custodia == null || custodia.Vehiculo == null) return false;

            custodia.EstadoCustodia = "DevueltoACliente";
            custodia.FechaLiberacionReal = DateTime.Now;
            custodia.UsuarioLiberoId = userId;
            custodia.ObservacionesLiberacion = observaciones ?? "Vehículo devuelto al cliente/deudor tras saldo o acuerdo con la entidad financiera.";

            var vehiculo = custodia.Vehiculo;
            vehiculo.Estado = "Entregado";
            vehiculo.FechaSalida = DateTime.Now;

            await _context.SaveChangesAsync();

            // Desactivar del POS si existía espejo
            await _syncService.SincronizarProductoEspejoAsync(vehiculo.Id);

            // Registrar en Timeline
            await _timeline.RegistrarAsync(
                vehiculo.Id,
                TipoEventoVehiculo.CambioEstado,
                $"Vehículo devuelto y entregado al titular/deudor ({custodia.ClienteDeudorNombre}) tras regularización con {custodia.Financiera?.Nombre}.",
                userId
            );

            return true;
        }

        public async Task<bool> ReubicarPatioAsync(int custodiaId, int almacenId, string? fila, string? posicion, string userId)
        {
            var custodia = await _context.VehiculoCustodiaRegistros
                .Include(c => c.Vehiculo)
                .FirstOrDefaultAsync(c => c.Id == custodiaId);

            if (custodia == null || custodia.Vehiculo == null) return false;

            custodia.AlmacenId = almacenId;
            custodia.Fila = fila;
            custodia.Posicion = posicion;

            custodia.Vehiculo.AlmacenId = almacenId;
            custodia.Vehiculo.Fila = fila;
            custodia.Vehiculo.Posicion = posicion;

            await _context.SaveChangesAsync();

            await _timeline.RegistrarAsync(
                custodia.VehiculoId,
                TipoEventoVehiculo.CambioPatio,
                $"Vehículo en custodia reubicado a Almacén ID {almacenId}, Fila: {fila ?? "-"}, Posición: {posicion ?? "-"}",
                userId
            );

            return true;
        }

        public async Task<List<VehiculoCustodiaRegistro>> ObtenerReporteAsync(int? financieraId, DateTime? desde, DateTime? hasta, string? estado)
        {
            var query = _context.VehiculoCustodiaRegistros
                .Include(c => c.Vehiculo!).ThenInclude(v => v.Marca)
                .Include(c => c.Vehiculo!).ThenInclude(v => v.Modelo)
                .Include(c => c.Vehiculo!).ThenInclude(v => v.Color)
                .Include(c => c.Financiera)
                .Include(c => c.Almacen)
                .AsQueryable();

            if (financieraId.HasValue)
                query = query.Where(c => c.FinancieraId == financieraId.Value);

            if (desde.HasValue)
                query = query.Where(c => c.FechaIngreso >= desde.Value.Date);

            if (hasta.HasValue)
                query = query.Where(c => c.FechaIngreso <= hasta.Value.Date.AddDays(1).AddTicks(-1));

            if (!string.IsNullOrWhiteSpace(estado) && estado != "Todos")
                query = query.Where(c => c.EstadoCustodia == estado);

            return await query.OrderByDescending(c => c.FechaIngreso).ToListAsync();
        }
    }
}
