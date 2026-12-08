using Facturapro.Data;
using Facturapro.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Services.Vehiculos
{
    /// <summary>
    /// Servicio para gestión de documentos del expediente de un vehículo.
    /// Acepta PDF, imágenes JPG/PNG. Tamaño máximo 20 MB.
    /// </summary>
    public interface IVehiculoDocumentoService
    {
        Task<VehiculoDocumento> SubirAsync(
            int vehiculoId,
            IFormFile archivo,
            string tipoDocumento,
            string? notas,
            DateTime? fechaEmision,
            DateTime? fechaVencimiento,
            string usuarioId,
            CancellationToken ct = default);

        Task EliminarAsync(int documentoId, string usuarioId);
        Task<VehiculoDocumento?> ObtenerPorIdAsync(int documentoId);
        Task<byte[]> ObtenerBytesAsync(int documentoId);
    }

    public class VehiculoDocumentoService : IVehiculoDocumentoService
    {
        public const int MaxBytes = 20 * 1024 * 1024; // 20 MB
        public static readonly string[] ExtensionesPermitidas = { ".pdf", ".jpg", ".jpeg", ".png" };

        private readonly ApplicationDbContext _context;
        private readonly IVehiculoTimelineService _timeline;
        private readonly IWebHostEnvironment _env;

        public VehiculoDocumentoService(ApplicationDbContext context, IVehiculoTimelineService timeline, IWebHostEnvironment env)
        {
            _context = context;
            _timeline = timeline;
            _env = env;
        }

        public async Task<VehiculoDocumento> SubirAsync(
            int vehiculoId,
            IFormFile archivo,
            string tipoDocumento,
            string? notas,
            DateTime? fechaEmision,
            DateTime? fechaVencimiento,
            string usuarioId,
            CancellationToken ct = default)
        {
            if (archivo == null || archivo.Length == 0)
                throw new InvalidOperationException("Archivo vacío");
            if (archivo.Length > MaxBytes)
                throw new InvalidOperationException($"El documento excede {MaxBytes / 1024 / 1024} MB");

            var extension = Path.GetExtension(archivo.FileName).ToLowerInvariant();
            if (Array.IndexOf(ExtensionesPermitidas, extension) < 0)
                throw new InvalidOperationException($"Extensión no permitida. Use: {string.Join(", ", ExtensionesPermitidas)}");

            var vehiculo = await _context.Vehiculos.FindAsync(new object?[] { vehiculoId }, ct);
            if (vehiculo == null) throw new InvalidOperationException("Vehículo no encontrado");

            var carpetaVin = Path.Combine(_env.WebRootPath, "uploads", "vehiculos", vehiculo.VIN, "documentos");
            Directory.CreateDirectory(carpetaVin);

            var nombreArchivo = $"{Guid.NewGuid():N}{extension}";
            var rutaCompleta = Path.Combine(carpetaVin, nombreArchivo);
            using (var stream = new FileStream(rutaCompleta, FileMode.Create))
            {
                await archivo.CopyToAsync(stream, ct);
            }

            var rutaRelativa = $"/uploads/vehiculos/{vehiculo.VIN}/documentos/{nombreArchivo}";

            var doc = new VehiculoDocumento
            {
                VehiculoId = vehiculoId,
                TipoDocumento = tipoDocumento,
                NombreArchivo = archivo.FileName,
                RutaArchivo = rutaRelativa,
                TipoMime = archivo.ContentType,
                TamanoBytes = archivo.Length,
                FechaEmision = fechaEmision,
                FechaVencimiento = fechaVencimiento,
                Notas = notas,
                SubidoPorId = string.IsNullOrEmpty(usuarioId) ? null : usuarioId,
                FechaSubida = DateTime.Now
            };

            _context.VehiculoDocumentos.Add(doc);
            await _context.SaveChangesAsync(ct);

            await _timeline.RegistrarAsync(
                vehiculoId: vehiculoId,
                tipoEvento: TipoEventoVehiculo.DocumentoSubido,
                usuarioId: usuarioId,
                descripcion: $"Documento ({tipoDocumento}) subido: {archivo.FileName}");

            return doc;
        }

        public async Task EliminarAsync(int documentoId, string usuarioId)
        {
            var doc = await _context.VehiculoDocumentos.FindAsync(documentoId);
            if (doc == null) return;

            try
            {
                var rutaCompleta = Path.Combine(_env.WebRootPath, doc.RutaArchivo.TrimStart('/'));
                if (File.Exists(rutaCompleta)) File.Delete(rutaCompleta);
            }
            catch { }

            _context.VehiculoDocumentos.Remove(doc);
            await _context.SaveChangesAsync();

            await _timeline.RegistrarAsync(
                vehiculoId: doc.VehiculoId,
                tipoEvento: TipoEventoVehiculo.DocumentoEliminado,
                usuarioId: usuarioId,
                descripcion: $"Documento eliminado: {doc.NombreArchivo}");
        }

        public Task<VehiculoDocumento?> ObtenerPorIdAsync(int documentoId)
        {
            return _context.VehiculoDocumentos.FirstOrDefaultAsync(d => d.Id == documentoId);
        }

        public async Task<byte[]> ObtenerBytesAsync(int documentoId)
        {
            var doc = await _context.VehiculoDocumentos.FindAsync(documentoId);
            if (doc == null) return Array.Empty<byte>();
            var rutaCompleta = Path.Combine(_env.WebRootPath, doc.RutaArchivo.TrimStart('/'));
            if (!File.Exists(rutaCompleta)) return Array.Empty<byte>();
            return await File.ReadAllBytesAsync(rutaCompleta);
        }
    }
}
