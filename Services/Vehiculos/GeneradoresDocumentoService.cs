using Facturapro.Data;
using Facturapro.Models.Entities;
using Facturapro.Models.Entities.Enums;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace Facturapro.Services.Vehiculos
{
    // ========================================================================
    // CARTA DE RUTA
    // ========================================================================
    public interface IGeneradorCartaRutaService
    {
        Task<byte[]> GenerarAsync(
            int vehiculoId,
            int? clienteId,
            string rutaDescripcion,
            string? paradas,
            int? kmSalida,
            int? kmLlegada,
            DateTime fecha,
            string? nota,
            string usuarioId);
    }

    public class GeneradorCartaRutaService : IGeneradorCartaRutaService
    {
        private readonly ApplicationDbContext _context;
        private readonly IPlantillaDocumentoService _plantilla;
        private readonly IWebHostEnvironment _env;
        private readonly IExpedientePlantillaService _expedientePlantilla;

        public GeneradorCartaRutaService(
            ApplicationDbContext context,
            IPlantillaDocumentoService plantilla,
            IWebHostEnvironment env,
            IExpedientePlantillaService expedientePlantilla)
        {
            _context = context;
            _plantilla = plantilla;
            _env = env;
            _expedientePlantilla = expedientePlantilla;
        }

        public async Task<byte[]> GenerarAsync(
            int vehiculoId,
            int? clienteId,
            string rutaDescripcion,
            string? paradas,
            int? kmSalida,
            int? kmLlegada,
            DateTime fecha,
            string? nota,
            string usuarioId)
        {
            var vehiculo = await _context.Vehiculos
                .Include(v => v.Marca)
                .Include(v => v.Modelo)
                .Include(v => v.Color)
                .Include(v => v.Sucursal)
                .FirstOrDefaultAsync(v => v.Id == vehiculoId);
            if (vehiculo == null) throw new InvalidOperationException("Vehículo no encontrado");

            Cliente? cliente = clienteId.HasValue
                ? await _context.Clientes.FindAsync(clienteId.Value)
                : null;

            var empresa = await _context.ConfiguracionEmpresas.FirstOrDefaultAsync();
            var usuario = await _context.Users.FindAsync(usuarioId);
            var vendedorNombre = usuario != null ? $"{usuario.Nombre} {usuario.Apellido}".Trim() : "Vendedor";

            var variables = DocumentoTokenResolver.ConstruirTokens(
                vehiculo: vehiculo,
                cliente: cliente,
                empresa: empresa,
                usuario: usuario,
                fecha: fecha,
                notas: nota,
                rutaDescripcion: rutaDescripcion,
                paradas: paradas,
                kmSalida: kmSalida,
                kmLlegada: kmLlegada);
            variables["NOTA_MODELO"] = nota ?? "⚠️ BORRADOR — Modelo definitivo pendiente de carga.";

            var contenido = await LeerPlantillaAsync("carta_ruta_contenido.txt");
            var rutaPlantillaDocx = await _expedientePlantilla.ObtenerRutaPlantillaActivaAsync("CartaRuta");
            return _plantilla.GenerarDocxConPlantillaOtexto(
                $"Carta de Ruta — {vehiculo.VIN}",
                contenido,
                rutaPlantillaDocx,
                variables);
        }

        private async Task<string> LeerPlantillaAsync(string filename)
        {
            var path = Path.Combine(_env.WebRootPath, "plantillas", "vehiculos", filename);
            return File.Exists(path) ? await File.ReadAllTextAsync(path) : string.Empty;
        }
    }

    // ========================================================================
    // CARTA COMPROMISO
    // ========================================================================
    public interface IGeneradorCartaCompromisoService
    {
        Task<byte[]> GenerarAsync(
            int vehiculoId,
            int clienteId,
            string compromisoDescripcion,
            DateTime fechaCumplimiento,
            string? condiciones,
            DateTime fecha,
            string? nota,
            string usuarioId);
    }

    public class GeneradorCartaCompromisoService : IGeneradorCartaCompromisoService
    {
        private readonly ApplicationDbContext _context;
        private readonly IPlantillaDocumentoService _plantilla;
        private readonly IWebHostEnvironment _env;
        private readonly IExpedientePlantillaService _expedientePlantilla;

        public GeneradorCartaCompromisoService(
            ApplicationDbContext context,
            IPlantillaDocumentoService plantilla,
            IWebHostEnvironment env,
            IExpedientePlantillaService expedientePlantilla)
        {
            _context = context;
            _plantilla = plantilla;
            _env = env;
            _expedientePlantilla = expedientePlantilla;
        }

        public async Task<byte[]> GenerarAsync(
            int vehiculoId,
            int clienteId,
            string compromisoDescripcion,
            DateTime fechaCumplimiento,
            string? condiciones,
            DateTime fecha,
            string? nota,
            string usuarioId)
        {
            var vehiculo = await _context.Vehiculos
                .Include(v => v.Marca).Include(v => v.Modelo)
                .Include(v => v.Sucursal)
                .FirstOrDefaultAsync(v => v.Id == vehiculoId);
            if (vehiculo == null) throw new InvalidOperationException("Vehículo no encontrado");

            var cliente = await _context.Clientes.FindAsync(clienteId);
            if (cliente == null) throw new InvalidOperationException("Cliente no encontrado");

            var empresa = await _context.ConfiguracionEmpresas.FirstOrDefaultAsync();
            var usuario = await _context.Users.FindAsync(usuarioId);
            var vendedorNombre = usuario != null ? $"{usuario.Nombre} {usuario.Apellido}".Trim() : "Vendedor";

            var variables = DocumentoTokenResolver.ConstruirTokens(
                vehiculo: vehiculo,
                cliente: cliente,
                empresa: empresa,
                usuario: usuario,
                fecha: fecha,
                notas: nota,
                compromisoDescripcion: compromisoDescripcion,
                fechaCumplimiento: fechaCumplimiento,
                condiciones: condiciones);
            variables["NOTA_MODELO"] = nota ?? "⚠️ BORRADOR — Modelo definitivo pendiente de carga.";

            var contenido = await LeerPlantillaAsync("carta_compromiso_contenido.txt");
            var rutaPlantillaDocx = await _expedientePlantilla.ObtenerRutaPlantillaActivaAsync("CartaCompromiso");
            return _plantilla.GenerarDocxConPlantillaOtexto(
                $"Carta Compromiso — {vehiculo.VIN}",
                contenido,
                rutaPlantillaDocx,
                variables);
        }

        private async Task<string> LeerPlantillaAsync(string filename)
        {
            var path = Path.Combine(_env.WebRootPath, "plantillas", "vehiculos", filename);
            return File.Exists(path) ? await File.ReadAllTextAsync(path) : string.Empty;
        }
    }

    // ========================================================================
    // ACUERDO DE PAGO
    // ========================================================================
    public interface IGeneradorAcuerdoPagoService
    {
        Task<byte[]> GenerarAsync(
            int vehiculoId,
            int clienteId,
            decimal montoTotal,
            int numeroCuotas,
            decimal montoCuota,
            string frecuencia,
            DateTime fechaPrimeraCuota,
            string? garantia,
            int diasGracia,
            decimal porcentajeMora,
            string? nota,
            string usuarioId);
    }

    public class GeneradorAcuerdoPagoService : IGeneradorAcuerdoPagoService
    {
        private readonly ApplicationDbContext _context;
        private readonly IPlantillaDocumentoService _plantilla;
        private readonly IWebHostEnvironment _env;
        private readonly IExpedientePlantillaService _expedientePlantilla;

        public GeneradorAcuerdoPagoService(
            ApplicationDbContext context,
            IPlantillaDocumentoService plantilla,
            IWebHostEnvironment env,
            IExpedientePlantillaService expedientePlantilla)
        {
            _context = context;
            _plantilla = plantilla;
            _env = env;
            _expedientePlantilla = expedientePlantilla;
        }

        public async Task<byte[]> GenerarAsync(
            int vehiculoId,
            int clienteId,
            decimal montoTotal,
            int numeroCuotas,
            decimal montoCuota,
            string frecuencia,
            DateTime fechaPrimeraCuota,
            string? garantia,
            int diasGracia,
            decimal porcentajeMora,
            string? nota,
            string usuarioId)
        {
            var vehiculo = await _context.Vehiculos
                .Include(v => v.Marca).Include(v => v.Modelo)
                .Include(v => v.Sucursal)
                .FirstOrDefaultAsync(v => v.Id == vehiculoId);
            if (vehiculo == null) throw new InvalidOperationException("Vehículo no encontrado");

            var cliente = await _context.Clientes.FindAsync(clienteId);
            if (cliente == null) throw new InvalidOperationException("Cliente no encontrado");

            var empresa = await _context.ConfiguracionEmpresas.FirstOrDefaultAsync();
            var usuario = await _context.Users.FindAsync(usuarioId);
            var vendedorNombre = usuario != null ? $"{usuario.Nombre} {usuario.Apellido}".Trim() : "Acreedor";

            // Calcular fecha última cuota en función de la frecuencia
            DateTime fechaUltimaCuota = fechaPrimeraCuota;
            for (int i = 1; i < numeroCuotas; i++)
            {
                fechaUltimaCuota = frecuencia.ToLowerInvariant() switch
                {
                    "semanal" => fechaUltimaCuota.AddDays(7),
                    "quincenal" => fechaUltimaCuota.AddDays(15),
                    "mensual" => fechaUltimaCuota.AddMonths(1),
                    "bimestral" => fechaUltimaCuota.AddMonths(2),
                    "trimestral" => fechaUltimaCuota.AddMonths(3),
                    _ => fechaUltimaCuota.AddMonths(1)
                };
            }

            var variables = DocumentoTokenResolver.ConstruirTokens(
                vehiculo: vehiculo,
                cliente: cliente,
                empresa: empresa,
                usuario: usuario,
                precio: montoTotal,
                numeroCuotas: numeroCuotas,
                montoCuota: montoCuota,
                frecuencia: frecuencia,
                fechaPrimeraCuota: fechaPrimeraCuota,
                garantia: garantia,
                diasGracia: diasGracia,
                porcentajeMora: porcentajeMora,
                notas: nota);
            variables["Fecha_Ultima_Cuota"] = fechaUltimaCuota.ToString("dd 'de' MMMM 'de' yyyy");
            variables["NOTA_MODELO"] = nota ?? "⚠️ BORRADOR — Modelo definitivo pendiente de carga.";

            var contenido = await LeerPlantillaAsync("acuerdo_pago_contenido.txt");
            var rutaPlantillaDocx = await _expedientePlantilla.ObtenerRutaPlantillaActivaAsync("AcuerdoPago");
            return _plantilla.GenerarDocxConPlantillaOtexto(
                $"Acuerdo de Pago — {vehiculo.VIN}",
                contenido,
                rutaPlantillaDocx,
                variables);
        }

        private async Task<string> LeerPlantillaAsync(string filename)
        {
            var path = Path.Combine(_env.WebRootPath, "plantillas", "vehiculos", filename);
            return File.Exists(path) ? await File.ReadAllTextAsync(path) : string.Empty;
        }
    }

    // ========================================================================
    // Helpers compartidos
    // ========================================================================
    internal static class GeneradoresDocumentoHelpers
    {
        /// <summary>Devuelve el <see cref="DisplayAttribute.Name"/> del enum o <see cref="Enum.ToString()"/> si no hay Display.</summary>
        public static string? DisplayName<TEnum>(TEnum? value) where TEnum : struct, Enum
        {
            if (value == null) return "";
            var member = typeof(TEnum).GetField(value.Value.ToString());
            if (member == null) return value.ToString();
            var display = member.GetCustomAttribute<DisplayAttribute>();
            return display?.GetName() ?? value.ToString();
        }
    }
}
