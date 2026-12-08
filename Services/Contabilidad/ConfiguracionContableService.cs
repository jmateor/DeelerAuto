using Facturapro.Data;
using Facturapro.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Services.Contabilidad
{
    /// <summary>
    /// Lookup de la cuenta contable que se usará para un evento. Si el
    /// contable configuró un mapeo personalizado en
    /// <c>ConfiguracionesContables</c>, se usa esa cuenta. Si no, se devuelve
    /// el default del catálogo DGII (buscado por código en
    /// <c>CuentasContables</c>).
    /// </summary>
    public interface IConfiguracionContableService
    {
        Task<int?> ObtenerCuentaIdParaEventoAsync(string tipoAsiento);
        Task<List<ConfiguracionContable>> ListarConfiguracionesAsync();
        Task GuardarConfiguracionAsync(string tipoAsiento, int cuentaId, string usuarioId, string? descripcion = null);
        Task SeedDefaultsAsync();
    }

    public class ConfiguracionContableService : IConfiguracionContableService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<ConfiguracionContableService> _logger;

        // Defaults DGII: tipo de evento → código de cuenta del catálogo DGII.
        private static readonly Dictionary<string, string> Defaults = new()
        {
            ["VentaContado"] = "1101.01",     // Caja General
            ["VentaCredito"] = "1102.01",     // CxC Clientes Nacionales
            ["DevolucionVenta"] = "4101.07",  // Devoluciones en Ventas (Contrasiento)
            ["NotaCredito"] = "4101.07",
            ["CobranzaCxC"] = "1101.01",      // Caja
            ["PagoCxP"] = "1101.01",          // Caja
            ["Compra"] = "5101.01",           // Costo de Vehículos Vendidos (Inventario)
            ["PagoComision"] = "5102.02",     // Comisiones a Vendedores (Gasto)
            ["GastoOperativo"] = "5102.01",   // Sueldos y Salarios (default genérico)
            ["ProvisionGarantia"] = "2105.01",// Provisión Garantía de Vehículos
            ["ReversoProvision"] = "4102.03", // Reversión de Provisiones (Ingreso)
            ["Depreciacion"] = "5103.04",     // Depreciación (Gasto)
            ["ISRRetenido"] = "2103.03",      // ISR Retenido por Pagar
            ["ITBISPercibido"] = "2103.01",   // ITBIS Percibido
            ["ITBISCréditoFiscal"] = "1104.04"// ITBIS Crédito Fiscal (Activo)
        };

        public ConfiguracionContableService(
            ApplicationDbContext context,
            ILogger<ConfiguracionContableService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<int?> ObtenerCuentaIdParaEventoAsync(string tipoAsiento)
        {
            // 1) Override del usuario (ConfiguracionesContables)
            var personalizada = await _context.ConfiguracionesContables
                .Where(c => c.TipoAsiento == tipoAsiento && c.Activo && c.CuentaContableId != null)
                .OrderByDescending(c => c.FechaModificacion)
                .FirstOrDefaultAsync();

            if (personalizada?.CuentaContableId != null)
                return personalizada.CuentaContableId;

            // 2) Default del catálogo DGII
            if (Defaults.TryGetValue(tipoAsiento, out var codigo))
            {
                var cuenta = await _context.CuentasContables.FirstOrDefaultAsync(c => c.Codigo == codigo);
                return cuenta?.Id;
            }

            _logger.LogWarning("No hay default DGII para el evento contable {Tipo}", tipoAsiento);
            return null;
        }

        public async Task<List<ConfiguracionContable>> ListarConfiguracionesAsync()
        {
            return await _context.ConfiguracionesContables
                .Include(c => c.CuentaContable)
                .OrderBy(c => c.TipoAsiento)
                .ToListAsync();
        }

        public async Task GuardarConfiguracionAsync(string tipoAsiento, int cuentaId, string usuarioId, string? descripcion = null)
        {
            var existente = await _context.ConfiguracionesContables
                .FirstOrDefaultAsync(c => c.TipoAsiento == tipoAsiento);

            if (existente == null)
            {
                existente = new ConfiguracionContable
                {
                    TipoAsiento = tipoAsiento,
                    CuentaContableId = cuentaId,
                    Descripcion = descripcion,
                    Activo = true,
                    FechaModificacion = DateTime.Now,
                    ModificadoPorId = usuarioId
                };
                _context.ConfiguracionesContables.Add(existente);
            }
            else
            {
                existente.CuentaContableId = cuentaId;
                existente.Descripcion = descripcion;
                existente.FechaModificacion = DateTime.Now;
                existente.ModificadoPorId = usuarioId;
                _context.ConfiguracionesContables.Update(existente);
            }

            await _context.SaveChangesAsync();
            _logger.LogInformation("Configuración contable {Tipo} → cuenta #{CuentaId}", tipoAsiento, cuentaId);
        }

        /// <summary>
        /// Asegura que existan registros en ConfiguracionesContables para cada
        /// evento DGII por defecto. Si ya existen, no hace nada (idempotente).
        /// </summary>
        public async Task SeedDefaultsAsync()
        {
            foreach (var kv in Defaults)
            {
                var existe = await _context.ConfiguracionesContables
                    .AnyAsync(c => c.TipoAsiento == kv.Key);
                if (existe) continue;

                var cuenta = await _context.CuentasContables.FirstOrDefaultAsync(c => c.Codigo == kv.Value);
                if (cuenta == null) continue; // el seed del plan de cuentas no ha corrido aún

                _context.ConfiguracionesContables.Add(new ConfiguracionContable
                {
                    TipoAsiento = kv.Key,
                    CuentaContableId = cuenta.Id,
                    Descripcion = $"Default DGII: {kv.Value}",
                    Activo = true,
                    FechaModificacion = DateTime.Now
                });
            }
            await _context.SaveChangesAsync();
        }
    }
}