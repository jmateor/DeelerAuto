using Facturapro.Data;
using Facturapro.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Services.Vehiculos
{
    /// <summary>
    /// Servicio para gestión de fotos de vehículos.
    /// Maneja upload, almacenamiento en disco, marcado de portada, reordenamiento.
    /// </summary>
    public interface IVehiculoFotoService
    {
        Task<VehiculoFoto> SubirAsync(int vehiculoId, IFormFile archivo, string? descripcion, string usuarioId, CancellationToken ct = default);
        Task EliminarAsync(int fotoId, string usuarioId);
        Task<bool> EstablecerPortadaAsync(int fotoId, string usuarioId);
        Task ReordenarAsync(int vehiculoId, int[] ordenIds, string usuarioId);
        Task<VehiculoFoto?> ObtenerPorIdAsync(int fotoId);
        Task<byte[]> ObtenerBytesAsync(int fotoId);
    }

    public class VehiculoFotoService : IVehiculoFotoService
    {
        public const int MaxBytes = 5 * 1024 * 1024; // 5 MB
        public static readonly string[] ExtensionesPermitidas = { ".jpg", ".jpeg", ".png", ".webp" };
        public const string RutaBase = "wwwroot/uploads/vehiculos";

        private readonly ApplicationDbContext _context;
        private readonly IVehiculoTimelineService _timeline;
        private readonly IWebHostEnvironment _env;

        public VehiculoFotoService(ApplicationDbContext context, IVehiculoTimelineService timeline, IWebHostEnvironment env)
        {
            _context = context;
            _timeline = timeline;
            _env = env;
        }

        /// <summary>Rechaza fotos vacías, demasiado grandes o con un formato no admitido antes de guardar el ingreso.</summary>
        public static void ValidarArchivo(IFormFile? archivo)
        {
            if (archivo == null || archivo.Length == 0) throw new InvalidOperationException("Adjunta una foto de esta condición de recepción.");
            if (archivo.Length > MaxBytes) throw new InvalidOperationException("La foto supera los 5 MB.");
            if (!ExtensionesPermitidas.Contains(Path.GetExtension(archivo.FileName).ToLowerInvariant())
                || !new[] { "image/jpeg", "image/png", "image/webp" }.Contains((archivo.ContentType ?? string.Empty).ToLowerInvariant()))
                throw new InvalidOperationException("Selecciona una imagen JPG, PNG o WEBP.");
        }

        public async Task<VehiculoFoto> SubirAsync(int vehiculoId, IFormFile archivo, string? descripcion, string usuarioId, CancellationToken ct = default)
        {
            ValidarArchivo(archivo);
            var extension = Path.GetExtension(archivo.FileName).ToLowerInvariant();

            var vehiculo = await _context.Vehiculos.FindAsync(new object?[] { vehiculoId }, ct);
            if (vehiculo == null) throw new InvalidOperationException("Vehículo no encontrado");

            // Crear carpeta por identificador para evitar usar texto del formulario como ruta.
            var carpetaVin = Path.Combine(_env.WebRootPath, "uploads", "vehiculos", vehiculo.Id.ToString(), "fotos");
            Directory.CreateDirectory(carpetaVin);

            var nombreArchivo = $"{Guid.NewGuid():N}{extension}";
            var rutaCompleta = Path.Combine(carpetaVin, nombreArchivo);

            using (var stream = new FileStream(rutaCompleta, FileMode.Create))
            {
                await archivo.CopyToAsync(stream, ct);
            }

            var rutaRelativa = $"/uploads/vehiculos/{vehiculo.Id}/fotos/{nombreArchivo}";

            var foto = new VehiculoFoto
            {
                VehiculoId = vehiculoId,
                RutaArchivo = rutaRelativa,
                NombreOriginal = archivo.FileName,
                TipoMime = archivo.ContentType,
                TamanoBytes = archivo.Length,
                Descripcion = descripcion,
                SubidoPorId = string.IsNullOrEmpty(usuarioId) ? null : usuarioId,
                FechaSubida = DateTime.Now,
                Orden = await ObtenerSiguienteOrdenAsync(vehiculoId, ct)
            };

            _context.VehiculoFotos.Add(foto);
            await _context.SaveChangesAsync(ct);

            await _timeline.RegistrarAsync(
                vehiculoId: vehiculoId,
                tipoEvento: TipoEventoVehiculo.FotoSubida,
                usuarioId: usuarioId,
                descripcion: $"Foto subida: {archivo.FileName}");

            return foto;
        }

        public async Task EliminarAsync(int fotoId, string usuarioId)
        {
            var foto = await _context.VehiculoFotos.FindAsync(fotoId);
            if (foto == null) return;

            // Eliminar archivo físico
            try
            {
                var rutaCompleta = Path.Combine(_env.WebRootPath, foto.RutaArchivo.TrimStart('/'));
                if (File.Exists(rutaCompleta)) File.Delete(rutaCompleta);
            }
            catch { /* ignore IO errors */ }

            _context.VehiculoFotos.Remove(foto);
            await _context.SaveChangesAsync();

            await _timeline.RegistrarAsync(
                vehiculoId: foto.VehiculoId,
                tipoEvento: TipoEventoVehiculo.FotoEliminada,
                usuarioId: usuarioId,
                descripcion: $"Foto eliminada: {foto.NombreOriginal}");
        }

        public async Task<bool> EstablecerPortadaAsync(int fotoId, string usuarioId)
        {
            var foto = await _context.VehiculoFotos.FindAsync(fotoId);
            if (foto == null) return false;

            // Quitar portada anterior
            var anteriores = await _context.VehiculoFotos
                .Where(f => f.VehiculoId == foto.VehiculoId && f.EsPortada && f.Id != fotoId)
                .ToListAsync();
            foreach (var a in anteriores) a.EsPortada = false;

            foto.EsPortada = true;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task ReordenarAsync(int vehiculoId, int[] ordenIds, string usuarioId)
        {
            var fotos = await _context.VehiculoFotos.Where(f => f.VehiculoId == vehiculoId).ToListAsync();
            for (int i = 0; i < ordenIds.Length; i++)
            {
                var f = fotos.FirstOrDefault(x => x.Id == ordenIds[i]);
                if (f != null) f.Orden = i + 1;
            }
            await _context.SaveChangesAsync();
        }

        public Task<VehiculoFoto?> ObtenerPorIdAsync(int fotoId)
        {
            return _context.VehiculoFotos.FirstOrDefaultAsync(f => f.Id == fotoId);
        }

        public async Task<byte[]> ObtenerBytesAsync(int fotoId)
        {
            var foto = await _context.VehiculoFotos.FindAsync(fotoId);
            if (foto == null) return Array.Empty<byte>();
            var rutaCompleta = Path.Combine(_env.WebRootPath, foto.RutaArchivo.TrimStart('/'));
            if (!File.Exists(rutaCompleta)) return Array.Empty<byte>();
            return await File.ReadAllBytesAsync(rutaCompleta);
        }

        private async Task<int> ObtenerSiguienteOrdenAsync(int vehiculoId, CancellationToken ct)
        {
            var max = await _context.VehiculoFotos
                .Where(f => f.VehiculoId == vehiculoId)
                .Select(f => (int?)f.Orden)
                .MaxAsync(ct);
            return (max ?? 0) + 1;
        }
    }
}
