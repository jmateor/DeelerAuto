using Facturapro.Data;
using Facturapro.Models;
using Facturapro.Models.Entities;
using Facturapro.Models.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace Facturapro.Services.Comisiones
{
    public interface IVendedorMetaService
    {
        Task<VentasLeaderboardViewModel> ObtenerLeaderboardAsync(int? mes = null, int? anio = null);
        Task<VendedorMeta?> ObtenerMetaAsync(string usuarioId, int mes, int anio);
        Task<VendedorMeta> GuardarMetaAsync(string usuarioId, int mes, int anio, int metaUnidades, decimal metaMonto, decimal bono, string? notas);
        Task<List<VehiculoAgingItemViewModel>> ObtenerVehiculosStockEstancadoAsync(int diasMinimos = 30);
    }

    public class VendedorMetaService : IVendedorMetaService
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<VendedorMetaService> _logger;

        public VendedorMetaService(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            ILogger<VendedorMetaService> logger)
        {
            _context = context;
            _userManager = userManager;
            _logger = logger;
        }

        public async Task<VentasLeaderboardViewModel> ObtenerLeaderboardAsync(int? mes = null, int? anio = null)
        {
            var targetMes = mes ?? DateTime.Today.Month;
            var targetAnio = anio ?? DateTime.Today.Year;
            var culture = new CultureInfo("es-DO");
            var nombreMes = culture.DateTimeFormat.GetMonthName(targetMes);
            nombreMes = char.ToUpper(nombreMes[0]) + nombreMes.Substring(1);

            var inicioMes = new DateTime(targetAnio, targetMes, 1);
            var finMes = inicioMes.AddMonths(1).AddTicks(-1);

            // Obtener todas las facturas de vehículos emitidas en el mes
            var facturasMes = await _context.Facturas
                .Include(f => f.Lineas).ThenInclude(l => l.Vehiculo)
                .Where(f => f.FechaEmision >= inicioMes && f.FechaEmision <= finMes && f.Estado != "Anulada")
                .ToListAsync();

            // Obtener comisiones calculadas en el mes
            var comisionesMes = await _context.ComisionCalculos
                .Where(c => c.FechaCalculo >= inicioMes && c.FechaCalculo <= finMes && c.Estado != Facturapro.Models.Entities.Enums.EstadoComision.Cancelada)
                .ToListAsync();

            // Obtener test drives del mes
            var testDrivesMes = await _context.VehiculoTestDrives
                .Where(t => t.FechaHoraInicio >= inicioMes && t.FechaHoraInicio <= finMes)
                .ToListAsync();

            // Metas de los vendedores en el mes
            var metasMes = await _context.VendedorMetas
                .Where(m => m.Mes == targetMes && m.Anio == targetAnio)
                .ToListAsync();

            // Usuarios / Vendedores activos
            var usuarios = await _userManager.Users.Where(u => u.Activo).ToListAsync();

            var ranking = new List<VendedorRankingItemViewModel>();

            foreach (var user in usuarios)
            {
                // Facturas emitidas por este vendedor (o donde fue asignado)
                var facturasUser = facturasMes.Where(f => f.UsuarioId == user.Id || (f.Lineas != null && f.Lineas.Any(l => l.Vehiculo != null && l.Vehiculo.UsuarioRecibioId == user.Id))).ToList();
                var comisionesUser = comisionesMes.Where(c => c.VendedorUsuarioId == user.Id).ToList();

                var unidadesVendidas = facturasUser.Where(f => f.Lineas != null).SelectMany(f => f.Lineas!).Count(l => l.VehiculoId.HasValue);
                var montoFacturado = facturasUser.Sum(f => f.Total);
                var margenGenerado = facturasUser.Where(f => f.Lineas != null).SelectMany(f => f.Lineas!)
                    .Where(l => l.Vehiculo != null)
                    .Sum(l => (l.PrecioUnitario - (l.Vehiculo?.CostoTotalReal ?? 0)));

                var comisionesGanadas = comisionesUser.Sum(c => c.MontoComision);

                var meta = metasMes.FirstOrDefault(m => m.UsuarioId == user.Id);
                var metaUnidades = meta?.MetaUnidades ?? 5;
                var metaMonto = meta?.MetaMontoFacturado ?? 5000000m;
                var bono = (unidadesVendidas >= metaUnidades && metaUnidades > 0) ? (meta?.BonoCumplimiento ?? 25000m) : 0m;

                ranking.Add(new VendedorRankingItemViewModel
                {
                    UsuarioId = user.Id,
                    NombreCompleto = $"{user.Nombre} {user.Apellido}".Trim(),
                    Email = user.Email ?? string.Empty,
                    UnidadesVendidas = unidadesVendidas,
                    MontoFacturado = montoFacturado,
                    MargenGenerado = Math.Max(0, margenGenerado),
                    ComisionesGanadas = comisionesGanadas,
                    MetaUnidades = metaUnidades,
                    MetaMonto = metaMonto,
                    BonoGanado = bono
                });
            }

            // Ordenar ranking: primero por unidades vendidas DESC, luego por monto facturado DESC
            ranking = ranking.OrderByDescending(r => r.UnidadesVendidas).ThenByDescending(r => r.MontoFacturado).ToList();

            for (int i = 0; i < ranking.Count; i++)
            {
                ranking[i].Posicion = i + 1;
            }

            // Métricas globales
            var totalVendidos = ranking.Sum(r => r.UnidadesVendidas);
            var totalFacturado = ranking.Sum(r => r.MontoFacturado);
            var totalMargen = ranking.Sum(r => r.MargenGenerado);
            var totalComisiones = ranking.Sum(r => r.ComisionesGanadas + r.BonoGanado);
            var totalTestDrives = testDrivesMes.Count;
            var tasaConversion = totalTestDrives > 0 ? Math.Round((decimal)totalVendidos / totalTestDrives * 100, 1) : 0;

            // Vehículos estancados (más de 30 días)
            var stockEstancado = await ObtenerVehiculosStockEstancadoAsync(30);

            return new VentasLeaderboardViewModel
            {
                Mes = targetMes,
                Anio = targetAnio,
                NombreMes = $"{nombreMes} {targetAnio}",
                TotalVehiculosVendidosMes = totalVendidos,
                TotalFacturadoMes = totalFacturado,
                TotalMargenGeneradoMes = totalMargen,
                TotalComisionesDevengadasMes = totalComisiones,
                TotalTestDrivesMes = totalTestDrives,
                TasaConversionTestDriveVenta = tasaConversion,
                RankingVendedores = ranking,
                VehiculosStockEstancado = stockEstancado
            };
        }

        public async Task<VendedorMeta?> ObtenerMetaAsync(string usuarioId, int mes, int anio)
        {
            return await _context.VendedorMetas.FirstOrDefaultAsync(m => m.UsuarioId == usuarioId && m.Mes == mes && m.Anio == anio);
        }

        public async Task<VendedorMeta> GuardarMetaAsync(string usuarioId, int mes, int anio, int metaUnidades, decimal metaMonto, decimal bono, string? notas)
        {
            var meta = await _context.VendedorMetas.FirstOrDefaultAsync(m => m.UsuarioId == usuarioId && m.Mes == mes && m.Anio == anio);

            if (meta == null)
            {
                meta = new VendedorMeta
                {
                    UsuarioId = usuarioId,
                    Mes = mes,
                    Anio = anio,
                    MetaUnidades = metaUnidades,
                    MetaMontoFacturado = metaMonto,
                    BonoCumplimiento = bono,
                    Notas = notas,
                    FechaAsignacion = DateTime.Now
                };
                _context.VendedorMetas.Add(meta);
            }
            else
            {
                meta.MetaUnidades = metaUnidades;
                meta.MetaMontoFacturado = metaMonto;
                meta.BonoCumplimiento = bono;
                meta.Notas = notas;
                meta.FechaAsignacion = DateTime.Now;
            }

            await _context.SaveChangesAsync();
            return meta;
        }

        public async Task<List<VehiculoAgingItemViewModel>> ObtenerVehiculosStockEstancadoAsync(int diasMinimos = 30)
        {
            var hoy = DateTime.Today;
            var vehiculosDisponibles = await _context.Vehiculos
                .Include(v => v.Marca)
                .Include(v => v.Modelo)
                .Include(v => v.Fotos)
                .Include(v => v.Gastos)
                .Where(v => v.Activo && (v.Estado == "Disponible" || v.Estado == "ListoParaVenta" || v.Estado == "Recibido"))
                .ToListAsync();

            var resultado = new List<VehiculoAgingItemViewModel>();

            foreach (var v in vehiculosDisponibles)
            {
                var dias = (int)(hoy - v.FechaIngreso.Date).TotalDays;
                if (dias >= diasMinimos)
                {
                    var foto = v.Fotos.OrderByDescending(f => f.EsPortada).FirstOrDefault()?.RutaArchivo;
                    resultado.Add(new VehiculoAgingItemViewModel
                    {
                        VehiculoId = v.Id,
                        VIN = v.VIN,
                        Resumen = $"{v.Marca?.Nombre} {v.Modelo?.Nombre} {v.Anio}",
                        DiasEnPatio = dias,
                        CostoTotalReal = v.CostoTotalReal,
                        PrecioVentaPublico = v.PrecioVentaPublico,
                        FotoPortada = foto
                    });
                }
            }

            return resultado.OrderByDescending(r => r.DiasEnPatio).ToList();
        }
    }
}
