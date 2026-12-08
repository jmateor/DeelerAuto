using Facturapro.Data;
using Facturapro.Models.Entities;
using Facturapro.Models.Entities.Enums;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Services.Clientes
{
    /// <summary>
    /// Gestor de documentos del expediente documental del cliente (KYC).
    /// Maneja upload a wwwroot/uploads/clientes/{clienteId}/{guid}{ext}, persistencia,
    /// marcado de estado, descarga y eliminación.
    /// </summary>
    public interface IClienteDocumentoService
    {
        Task<ClienteDocumento> SubirAsync(
            int clienteId,
            IFormFile archivo,
            TipoDocumentoCliente tipo,
            DateTime? fechaEmision,
            DateTime? fechaVencimiento,
            string? notas,
            string usuarioId,
            CancellationToken ct = default);

        Task EliminarAsync(int documentoId, string usuarioId);
        Task<bool> MarcarValidoAsync(int documentoId, string usuarioId);
        Task<bool> MarcarRechazadoAsync(int documentoId, string usuarioId, string motivo);
        Task<ClienteDocumento?> ObtenerPorIdAsync(int documentoId);
        Task<byte[]> ObtenerBytesAsync(int documentoId);
        Task<EstadoDocumentoCliente> RecalcularEstadoAsync(ClienteDocumento doc);
    }

    public class ClienteDocumentoService : IClienteDocumentoService
    {
        public const int MaxBytes = 3 * 1024 * 1024; // 3 MB
        public static readonly string[] ExtensionesPermitidas = { ".jpg", ".jpeg", ".png", ".webp", ".pdf" };
        public static readonly string[] MimePermitidos = { "image/jpeg", "image/jpg", "image/png", "image/webp", "application/pdf" };

        private readonly ApplicationDbContext _context;
        private readonly IClienteTimelineService _timeline;
        private readonly IWebHostEnvironment _env;

        public ClienteDocumentoService(
            ApplicationDbContext context,
            IClienteTimelineService timeline,
            IWebHostEnvironment env)
        {
            _context = context;
            _timeline = timeline;
            _env = env;
        }

        public async Task<ClienteDocumento> SubirAsync(
            int clienteId,
            IFormFile archivo,
            TipoDocumentoCliente tipo,
            DateTime? fechaEmision,
            DateTime? fechaVencimiento,
            string? notas,
            string usuarioId,
            CancellationToken ct = default)
        {
            ValidarArchivo(archivo);
            var ext = Path.GetExtension(archivo.FileName).ToLowerInvariant();

            var cliente = await _context.Clientes.FindAsync(new object?[] { clienteId }, ct);
            if (cliente == null) throw new InvalidOperationException("Cliente no encontrado");

            // Crear carpeta del cliente
            var carpetaCliente = Path.Combine(_env.WebRootPath, "uploads", "clientes", clienteId.ToString());
            Directory.CreateDirectory(carpetaCliente);

            var nombreArchivo = $"{Guid.NewGuid():N}{ext}";
            var rutaCompleta = Path.Combine(carpetaCliente, nombreArchivo);

            using (var stream = new FileStream(rutaCompleta, FileMode.Create))
            {
                await archivo.CopyToAsync(stream, ct);
            }

            var rutaRelativa = $"/uploads/clientes/{clienteId}/{nombreArchivo}";

            var doc = new ClienteDocumento
            {
                ClienteId = clienteId,
                TipoDocumento = tipo,
                NombreArchivo = archivo.FileName,
                RutaArchivo = rutaRelativa,
                TipoMime = archivo.ContentType,
                TamanoBytes = archivo.Length,
                FechaEmision = fechaEmision,
                FechaVencimiento = fechaVencimiento,
                Estado = EstadoDocumentoCliente.Pendiente,
                Notas = notas,
                SubidoPorId = string.IsNullOrEmpty(usuarioId) ? string.Empty : usuarioId,
                FechaSubida = DateTime.Now
            };

            // Auto-estado: si tiene fecha de vencimiento y ya pasó, marcar Vencido
            await RecalcularEstadoAsync(doc);

            _context.ClienteDocumentos.Add(doc);
            await _context.SaveChangesAsync(ct);

            await _timeline.RegistrarAsync(
                clienteId: clienteId,
                tipoEvento: ClienteEvento.Tipos.DocumentoSubido,
                usuarioId: usuarioId,
                descripcion: $"Documento subido: {tipo} — {archivo.FileName}");

            return doc;
        }

        /// <summary>Valida un adjunto antes de crear el cliente o escribir archivos en disco.</summary>
        public static void ValidarArchivo(IFormFile archivo)
        {
            if (archivo == null || archivo.Length == 0)
                throw new InvalidOperationException("Seleccione un archivo que no esté vacío.");
            if (archivo.Length > MaxBytes)
                throw new InvalidOperationException($"El archivo excede el tamaño máximo de {MaxBytes / 1024 / 1024} MB.");
            var ext = Path.GetExtension(archivo.FileName).ToLowerInvariant();
            if (Array.IndexOf(ExtensionesPermitidas, ext) < 0)
                throw new InvalidOperationException($"Extensión no permitida. Use: {string.Join(", ", ExtensionesPermitidas)}.");
            if (!string.IsNullOrEmpty(archivo.ContentType) && Array.IndexOf(MimePermitidos, archivo.ContentType) < 0)
                throw new InvalidOperationException("Tipo de archivo no permitido.");
        }

        public async Task EliminarAsync(int documentoId, string usuarioId)
        {
            var doc = await _context.ClienteDocumentos.FindAsync(documentoId);
            if (doc == null) return;

            // Eliminar archivo físico
            try
            {
                var rutaCompleta = Path.Combine(_env.WebRootPath, doc.RutaArchivo.TrimStart('/'));
                if (File.Exists(rutaCompleta)) File.Delete(rutaCompleta);
            }
            catch { /* ignore IO errors */ }

            var clienteId = doc.ClienteId;
            var tipo = doc.TipoDocumento;
            var nombre = doc.NombreArchivo;

            _context.ClienteDocumentos.Remove(doc);
            await _context.SaveChangesAsync();

            await _timeline.RegistrarAsync(
                clienteId: clienteId,
                tipoEvento: ClienteEvento.Tipos.DocumentoEliminado,
                usuarioId: usuarioId,
                descripcion: $"Documento eliminado: {tipo} — {nombre}");
        }

        public async Task<bool> MarcarValidoAsync(int documentoId, string usuarioId)
        {
            var doc = await _context.ClienteDocumentos.FindAsync(documentoId);
            if (doc == null) return false;
            doc.Estado = EstadoDocumentoCliente.Valido;
            await _context.SaveChangesAsync();
            await _timeline.RegistrarAsync(doc.ClienteId, ClienteEvento.Tipos.DocumentoValidado, usuarioId,
                $"Documento validado: {doc.TipoDocumento} — {doc.NombreArchivo}");
            return true;
        }

        public async Task<bool> MarcarRechazadoAsync(int documentoId, string usuarioId, string motivo)
        {
            var doc = await _context.ClienteDocumentos.FindAsync(documentoId);
            if (doc == null) return false;
            doc.Estado = EstadoDocumentoCliente.Rechazado;
            if (!string.IsNullOrEmpty(motivo))
                doc.Notas = string.IsNullOrEmpty(doc.Notas) ? $"Rechazado: {motivo}" : $"{doc.Notas}\nRechazado: {motivo}";
            await _context.SaveChangesAsync();
            await _timeline.RegistrarAsync(doc.ClienteId, ClienteEvento.Tipos.DocumentoRechazado, usuarioId,
                $"Documento rechazado: {doc.TipoDocumento} — {motivo}");
            return true;
        }

        public Task<ClienteDocumento?> ObtenerPorIdAsync(int documentoId) =>
            _context.ClienteDocumentos.FirstOrDefaultAsync(d => d.Id == documentoId);

        public async Task<byte[]> ObtenerBytesAsync(int documentoId)
        {
            var doc = await _context.ClienteDocumentos.FindAsync(documentoId);
            if (doc == null) return Array.Empty<byte>();
            var rutaCompleta = Path.Combine(_env.WebRootPath, doc.RutaArchivo.TrimStart('/'));
            if (!File.Exists(rutaCompleta)) return Array.Empty<byte>();
            return await File.ReadAllBytesAsync(rutaCompleta);
        }

        public Task<EstadoDocumentoCliente> RecalcularEstadoAsync(ClienteDocumento doc)
        {
            if (doc.FechaVencimiento.HasValue && doc.FechaVencimiento.Value < DateTime.Today)
                doc.Estado = EstadoDocumentoCliente.Vencido;
            return Task.FromResult(doc.Estado);
        }
    }
}
