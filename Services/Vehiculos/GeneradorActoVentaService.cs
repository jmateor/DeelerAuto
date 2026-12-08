using Facturapro.Data;
using Facturapro.Models.Entities;
using Facturapro.Models.Entities.Enums;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace Facturapro.Services.Vehiculos
{
    /// <summary>
    /// Genera el documento "Acto de Venta" para un vehículo.
    /// Usa el contenido plantilla desde wwwroot/plantillas/vehiculos/acto_venta_contenido.txt
    /// o un texto por defecto, sustituyendo los tokens {{Token}} con datos reales.
    /// </summary>
    public interface IGeneradorActoVentaService
    {
        Task<byte[]> GenerarAsync(int vehiculoId, int clienteId, decimal precio, string? metodoPago, string usuarioId);
    }

    public class GeneradorActoVentaService : IGeneradorActoVentaService
    {
        private readonly ApplicationDbContext _context;
        private readonly IPlantillaDocumentoService _plantilla;
        private readonly IWebHostEnvironment _env;
        private readonly IExpedientePlantillaService _expedientePlantilla;

        public GeneradorActoVentaService(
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

        public async Task<byte[]> GenerarAsync(int vehiculoId, int clienteId, decimal precio, string? metodoPago, string usuarioId)
        {
            var vehiculo = await _context.Vehiculos
                .Include(v => v.Marca)
                .Include(v => v.Modelo)
                .Include(v => v.Color)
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
                precio: precio,
                metodoPago: metodoPago);

            // Cargar contenido plantilla .txt como fallback
            string contenido;
            var rutaTxt = Path.Combine(_env.WebRootPath, "plantillas", "vehiculos", "acto_venta_contenido.txt");
            if (File.Exists(rutaTxt))
                contenido = await File.ReadAllTextAsync(rutaTxt);
            else
                contenido = GetContenidoPorDefecto();

            // Si hay plantilla .docx activa para esta categoría, preferirla (preserva formato).
            var rutaPlantillaDocx = await _expedientePlantilla.ObtenerRutaPlantillaActivaAsync("ActoVenta");

            return _plantilla.GenerarDocxConPlantillaOtexto(
                "Acto de Venta de Vehículo",
                contenido,
                rutaPlantillaDocx,
                variables);
        }

        /// <summary>Devuelve el <see cref="DisplayAttribute.Name"/> del enum o <see cref="Enum.ToString()"/> si no hay Display.</summary>
        private static string? DisplayName<TEnum>(TEnum? value) where TEnum : struct, Enum
        {
            if (value == null) return "";
            var member = typeof(TEnum).GetField(value.Value.ToString());
            if (member == null) return value.ToString();
            var display = member.GetCustomAttribute<DisplayAttribute>();
            return display?.GetName() ?? value.ToString();
        }

        private static string GetContenidoPorDefecto() => @"ACTO DE VENTA DE VEHÍCULO

En la ciudad de {{Sucursal_Ciudad}}, a los {{Fecha}}, entre {{Empresa_Nombre}} (RNC {{Empresa_RNC}}) y {{Cliente_TipoPersona}} {{Cliente_Nombre}} (RNC/Cédula {{Cliente_RNC}}), se firma el presente acto de venta del siguiente vehículo:

Vendedor: {{Empresa_Nombre}}, RNC {{Empresa_RNC}}, dirección {{Empresa_Direccion}}, representado por {{Vendedor_Nombre}}.

Comprador ({{Cliente_TipoPersona}}):
  Nombre: {{Cliente_Nombre}}
  RNC / Cédula: {{Cliente_RNC}}
  Estado civil: {{Estado_Civil}}
  Nacionalidad: {{Cliente_Nacionalidad}}
  Profesión / Oficio: {{Cliente_Oficio}}
  Dirección: {{Cliente_Direccion}}, {{Cliente_Ciudad}}
  Teléfono: {{Cliente_Telefono}}
  Email: {{Cliente_Email}}
  Licencia de conducir: {{Licencia_Numero}}, categoría {{Licencia_Categoria}}, vigente hasta {{Licencia_FechaVencimiento}}.

Vehículo:
  Marca: {{Vehiculo_Marca}}
  Modelo: {{Vehiculo_Modelo}}
  Año: {{Vehiculo_Anio}}
  VIN: {{Vehiculo_VIN}}
  Placa: {{Vehiculo_Placa}}
  Color: {{Vehiculo_Color}}
  Motor: {{Vehiculo_Motor}}
  Chasis: {{Vehiculo_Chasis}}
  Cilindrada: {{Vehiculo_Cilindrada}}
  Transmisión: {{Vehiculo_Transmision}}
  Combustible: {{Vehiculo_Combustible}}

Precio: {{Precio_EnLetras}} ({{Precio_Numero}})
Método de pago: {{Metodo_Pago}}

Firmado por:
Vendedor: {{Vendedor_Nombre}}
Comprador: {{Cliente_Nombre}}
";
    }
}