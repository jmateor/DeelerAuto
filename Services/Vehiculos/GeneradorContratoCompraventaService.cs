using Facturapro.Data;
using Facturapro.Models.Entities;
using Facturapro.Models.Entities.Enums;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace Facturapro.Services.Vehiculos
{
    /// <summary>
    /// Genera el Contrato de Compra-Venta de un vehículo con tokens sustituidos.
    /// </summary>
    public interface IGeneradorContratoCompraventaService
    {
        Task<byte[]> GenerarAsync(
            int vehiculoId,
            int clienteId,
            decimal precio,
            decimal reservaMonto,
            string metodoPago,
            DateTime fechaEntrega,
            string usuarioId);
    }

    public class GeneradorContratoCompraventaService : IGeneradorContratoCompraventaService
    {
        private readonly ApplicationDbContext _context;
        private readonly IPlantillaDocumentoService _plantilla;
        private readonly IWebHostEnvironment _env;
        private readonly IExpedientePlantillaService _expedientePlantilla;

        public GeneradorContratoCompraventaService(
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
            decimal precio,
            decimal reservaMonto,
            string metodoPago,
            DateTime fechaEntrega,
            string usuarioId)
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
                reservaMonto: reservaMonto,
                metodoPago: metodoPago,
                fechaEntrega: fechaEntrega);

            string contenido;
            var rutaTxt = Path.Combine(_env.WebRootPath, "plantillas", "vehiculos", "contrato_compraventa_contenido.txt");
            if (File.Exists(rutaTxt))
                contenido = await File.ReadAllTextAsync(rutaTxt);
            else
                contenido = GetContenidoPorDefecto();

            // Si hay plantilla .docx activa para esta categoría, preferirla (preserva formato).
            var rutaPlantillaDocx = await _expedientePlantilla.ObtenerRutaPlantillaActivaAsync("ContratoCompraventa");

            return _plantilla.GenerarDocxConPlantillaOtexto(
                $"Contrato Compra-Venta {variables["Numero_Contrato"]}",
                contenido,
                rutaPlantillaDocx,
                variables);
        }

        private static string? DisplayName<TEnum>(TEnum? value) where TEnum : struct, Enum
        {
            if (value == null) return "";
            var member = typeof(TEnum).GetField(value.Value.ToString());
            if (member == null) return value.ToString();
            var display = member.GetCustomAttribute<DisplayAttribute>();
            return display?.GetName() ?? value.ToString();
        }

        private static string GetContenidoPorDefecto() => @"CONTRATO DE COMPRA-VENTA DE VEHÍCULO

Contrato: {{Numero_Contrato}}
Fecha: {{Fecha}}

Vendedor: {{Empresa_Nombre}} (RNC {{Vendedor_RNC}}), dirección {{Vendedor_Direccion}}, representado por {{Vendedor_Nombre}}.

Comprador ({{Cliente_TipoPersona}}):
  Nombre: {{Cliente_Nombre}}
  RNC / Cédula: {{Cliente_RNC}}
  Estado civil: {{Estado_Civil}}
  Nacionalidad: {{Cliente_Nacionalidad}}
  Profesión / Oficio: {{Cliente_Oficio}}
  Dirección: {{Cliente_Direccion}}, {{Cliente_Ciudad}}
  Teléfono: {{Cliente_Telefono}}
  Email: {{Cliente_Email}}
  Licencia: {{Licencia_Numero}}, cat. {{Licencia_Categoria}}, vence {{Licencia_FechaVencimiento}}.

Vehículo: {{Vehiculo_Marca}} {{Vehiculo_Modelo}} {{Vehiculo_Anio}}
  VIN: {{Vehiculo_VIN}}
  Placa: {{Vehiculo_Placa}}
  Color: {{Vehiculo_Color}}
  Motor: {{Vehiculo_Motor}}
  Chasis: {{Vehiculo_Chasis}}
  Kilometraje: {{Vehiculo_Kilometraje}} km
  Condición: {{Vehiculo_Condicion}}
  Origen: {{Vehiculo_Origen}}

Precio total: {{Precio_EnLetras}} ({{Precio_Numero}})
Reserva: {{Reserva_Monto}}
Saldo: {{Saldo_Monto}}
Fecha de entrega: {{Fecha_Entrega}}
Método de pago: {{Metodo_Pago}}

Firmado en {{Sucursal_Ciudad}}.

Vendedor: {{Vendedor_Nombre}}
Comprador: {{Cliente_Nombre}}
";
    }
}
