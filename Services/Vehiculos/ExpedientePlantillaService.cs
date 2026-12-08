using Facturapro.Data;
using Facturapro.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Facturapro.Services.Vehiculos
{
    // ============================================================================
    // DTOs y record types
    // ============================================================================

    /// <summary>
    /// Datos para subir una nueva plantilla .docx desde la UI de Admin.
    /// </summary>
    public record SubirPlantillaDto(string CategoriaSlug, IFormFile Archivo, string? Descripcion);

    /// <summary>
    /// Token editable desde la vista de tokens (descripción + flag descartado).
    /// </summary>
    public record TokenEditDto(string Token, string? Descripcion, bool Descartado);

    /// <summary>
    /// Vista de lista de una plantilla: datos de la plantilla + resumen de tokens.
    /// </summary>
    public record ExpedientePlantillaListItem(
        ExpedientePlantilla Plantilla,
        int CantidadTokens,
        int CantidadTokensDescartados,
        List<ExpedientePlantillaToken> Tokens);

    // ============================================================================
    // Interfaz
    // ============================================================================

    public interface IExpedientePlantillaService
    {
        Task<List<ExpedientePlantillaListItem>> ListarPorCategoriaAsync();
        Task<ExpedientePlantilla?> ObtenerPorIdAsync(int id);
        Task<int> SubirAsync(SubirPlantillaDto dto, string usuarioId, CancellationToken ct = default);
        Task<bool> ActualizarDescripcionAsync(int id, string? descripcion, string usuarioId);
        Task<bool> ActualizarTokensAsync(int id, List<TokenEditDto> tokens, string usuarioId);
        Task<bool> ActivarAsync(int id, string usuarioId);
        Task<bool> DesactivarAsync(int id, string usuarioId);
        Task<bool> EliminarAsync(int id, string usuarioId);
        Task<string?> ObtenerRutaPlantillaActivaAsync(string categoriaSlug);
        Task<(byte[] Bytes, string Nombre, string Mime)?> ObtenerBytesOriginalAsync(int id);
    }

    // ============================================================================
    // Implementación
    // ============================================================================

    public class ExpedientePlantillaService : IExpedientePlantillaService
    {
        public const int MaxBytes = 10 * 1024 * 1024; // 10 MB
        public static readonly string[] ExtensionesPermitidas = { ".docx" };
        public static readonly string[] MimePermitidos =
        {
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            "application/octet-stream" // Word a veces envía este MIME
        };

        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;
        private readonly IDocxTokenScannerService _scanner;
        private readonly ILogger<ExpedientePlantillaService> _logger;

        public ExpedientePlantillaService(
            ApplicationDbContext context,
            IWebHostEnvironment env,
            IDocxTokenScannerService scanner,
            ILogger<ExpedientePlantillaService> logger)
        {
            _context = context;
            _env = env;
            _scanner = scanner;
            _logger = logger;
        }

        // ------------------------------------------------------------------------
        // Listado
        // ------------------------------------------------------------------------

        public async Task<List<ExpedientePlantillaListItem>> ListarPorCategoriaAsync()
        {
            var todas = await _context.ExpedientePlantillas
                .AsNoTracking()
                .Include(p => p.SubidoPor)
                .Include(p => p.Tokens)
                .OrderByDescending(p => p.FechaSubida)
                .ToListAsync();

            return todas
                .GroupBy(p => p.CategoriaSlug)
                .Select(g => new ExpedientePlantillaListItem(
                    Plantilla: g.OrderByDescending(p => p.FechaSubida).First(),
                    CantidadTokens: g.First().Tokens.Count,
                    CantidadTokensDescartados: g.First().Tokens.Count(t => t.Descartado),
                    Tokens: g.First().Tokens.OrderBy(t => t.Orden).ThenBy(t => t.Token).ToList()))
                .ToList();
        }

        public async Task<ExpedientePlantilla?> ObtenerPorIdAsync(int id)
        {
            return await _context.ExpedientePlantillas
                .Include(p => p.Tokens)
                .Include(p => p.SubidoPor)
                .FirstOrDefaultAsync(p => p.Id == id);
        }

        // ------------------------------------------------------------------------
        // Subir
        // ------------------------------------------------------------------------

        public async Task<int> SubirAsync(SubirPlantillaDto dto, string usuarioId, CancellationToken ct = default)
        {
            if (dto.Archivo == null || dto.Archivo.Length == 0)
                throw new InvalidOperationException("El archivo está vacío.");

            if (dto.Archivo.Length > MaxBytes)
                throw new InvalidOperationException(
                    $"El archivo excede el máximo permitido de {MaxBytes / 1024 / 1024} MB.");

            var extension = Path.GetExtension(dto.Archivo.FileName).ToLowerInvariant();
            if (Array.IndexOf(ExtensionesPermitidas, extension) < 0)
                throw new InvalidOperationException(
                    $"Solo se aceptan archivos .docx. Recibido: {extension}");

            if (!string.IsNullOrEmpty(dto.Archivo.ContentType) &&
                Array.IndexOf(MimePermitidos, dto.Archivo.ContentType) < 0)
            {
                _logger.LogWarning(
                    "MIME inesperado en subida de plantilla {Archivo}: {Mime}",
                    dto.Archivo.FileName, dto.Archivo.ContentType);
            }

            if (string.IsNullOrEmpty(dto.CategoriaSlug))
                throw new InvalidOperationException("Debe especificar la categoría de la plantilla.");

            // Guardar a disco primero (necesitamos la ruta para que el scanner pueda leer)
            var carpeta = Path.Combine(_env.WebRootPath, "uploads", "plantillas", "expediente", dto.CategoriaSlug);
            Directory.CreateDirectory(carpeta);

            var nombreDisco = $"{Guid.NewGuid():N}.docx";
            var rutaCompleta = Path.Combine(carpeta, nombreDisco);

            await using (var fs = new FileStream(rutaCompleta, FileMode.Create))
                await dto.Archivo.CopyToAsync(fs, ct);

            // Escanear tokens. Si el archivo está corrupto, rollback del archivo recién subido.
            List<TokenDetectado> tokensDetectados;
            try
            {
                tokensDetectados = await _scanner.EscanearAsync(rutaCompleta, ct);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "El .docx subido a {Categoria} no se pudo escanear. Se borra del disco.",
                    dto.CategoriaSlug);
                try { File.Delete(rutaCompleta); } catch { /* swallow */ }
                throw new InvalidOperationException(
                    "El archivo .docx está corrupto o no se puede leer. Verifique que sea un documento Word válido.",
                    ex);
            }

            var rutaRelativa = $"/uploads/plantillas/expediente/{dto.CategoriaSlug}/{nombreDisco}";

            string? subidoPorIdValido = null;
            if (!string.IsNullOrEmpty(usuarioId) && await _context.Users.AnyAsync(u => u.Id == usuarioId, ct))
            {
                subidoPorIdValido = usuarioId;
            }

            var mime = dto.Archivo.ContentType ?? MimePermitidos[0];
            if (mime.Length > 150)
            {
                mime = mime.Substring(0, 150);
            }

            var plantilla = new ExpedientePlantilla
            {
                CategoriaSlug = dto.CategoriaSlug,
                NombreArchivo = dto.Archivo.FileName,
                RutaArchivo = rutaRelativa,
                TipoMime = mime,
                TamanoBytes = dto.Archivo.Length,
                Activa = false, // se activa manualmente desde la vista de Tokens
                Descripcion = dto.Descripcion,
                SubidoPorId = subidoPorIdValido,
                FechaSubida = DateTime.Now
            };

            _context.ExpedientePlantillas.Add(plantilla);
            await _context.SaveChangesAsync(ct);

            // Persistir tokens detectados
            if (tokensDetectados.Count > 0)
            {
                var orden = 0;
                foreach (var td in tokensDetectados)
                {
                    _context.ExpedientePlantillaTokens.Add(new ExpedientePlantillaToken
                    {
                        ExpedientePlantillaId = plantilla.Id,
                        Token = td.Token,
                        Ocurrencias = td.Ocurrencias,
                        Descartado = false,
                        Descripcion = null,
                        Orden = orden++
                    });
                }
                await _context.SaveChangesAsync(ct);
            }

            _logger.LogInformation(
                "Plantilla {Id} subida para {Categoria} por {Usuario}: {Archivo} ({Tamano} bytes, {Tokens} tokens detectados)",
                plantilla.Id, dto.CategoriaSlug, usuarioId, dto.Archivo.FileName, dto.Archivo.Length, tokensDetectados.Count);

            return plantilla.Id;
        }

        // ------------------------------------------------------------------------
        // Actualizar descripción / tokens
        // ------------------------------------------------------------------------

        public async Task<bool> ActualizarDescripcionAsync(int id, string? descripcion, string usuarioId)
        {
            var plantilla = await _context.ExpedientePlantillas.FindAsync(id);
            if (plantilla == null) return false;

            plantilla.Descripcion = descripcion;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> ActualizarTokensAsync(int id, List<TokenEditDto> tokens, string usuarioId)
        {
            var plantilla = await _context.ExpedientePlantillas
                .Include(p => p.Tokens)
                .FirstOrDefaultAsync(p => p.Id == id);
            if (plantilla == null) return false;

            // Aplicar diff: el cliente envía todos los tokens visibles en la vista.
            // Solo actualizamos los que vinieron; los demás quedan como están.
            foreach (var edit in tokens)
            {
                var existente = plantilla.Tokens.FirstOrDefault(t =>
                    string.Equals(t.Token, edit.Token, StringComparison.OrdinalIgnoreCase));
                if (existente == null) continue;

                existente.Descripcion = edit.Descripcion;
                existente.Descartado = edit.Descartado;
            }

            await _context.SaveChangesAsync();
            return true;
        }

        // ------------------------------------------------------------------------
        // Activar / desactivar (transaccional, una sola activa por categoría)
        // ------------------------------------------------------------------------

        public async Task<bool> ActivarAsync(int id, string usuarioId)
        {
            var plantilla = await _context.ExpedientePlantillas.FindAsync(id);
            if (plantilla == null) return false;

            // Verificar que tenga al menos 1 token no descartado
            var tokensActivos = await _context.ExpedientePlantillaTokens
                .CountAsync(t => t.ExpedientePlantillaId == id && !t.Descartado);
            if (tokensActivos == 0)
                throw new InvalidOperationException(
                    "No se puede activar la plantilla porque todos los tokens están descartados. Revise la lista de tokens antes de activar.");

            await using var tx = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

            try
            {
                // Desactivar otras plantillas activas de la misma categoría
                var otrasActivas = await _context.ExpedientePlantillas
                    .Where(p => p.CategoriaSlug == plantilla.CategoriaSlug && p.Activa && p.Id != id)
                    .ToListAsync();
                foreach (var o in otrasActivas) o.Activa = false;

                string? activadaPorIdValido = null;
                if (!string.IsNullOrEmpty(usuarioId) && await _context.Users.AnyAsync(u => u.Id == usuarioId))
                {
                    activadaPorIdValido = usuarioId;
                }

                plantilla.Activa = true;
                plantilla.ActivadaPorId = activadaPorIdValido;
                plantilla.FechaActivacion = DateTime.Now;

                await _context.SaveChangesAsync();
                await tx.CommitAsync();

                _logger.LogInformation(
                    "Plantilla {Id} activada para {Categoria} por {Usuario}. {Otras} desactivadas previamente.",
                    id, plantilla.CategoriaSlug, usuarioId, otrasActivas.Count);

                return true;
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }
        }

        public async Task<bool> DesactivarAsync(int id, string usuarioId)
        {
            var plantilla = await _context.ExpedientePlantillas.FindAsync(id);
            if (plantilla == null) return false;

            plantilla.Activa = false;
            plantilla.ActivadaPorId = null;
            plantilla.FechaActivacion = null;

            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "Plantilla {Id} desactivada por {Usuario}", id, usuarioId);

            return true;
        }

        // ------------------------------------------------------------------------
        // Eliminar
        // ------------------------------------------------------------------------

        public async Task<bool> EliminarAsync(int id, string usuarioId)
        {
            var plantilla = await _context.ExpedientePlantillas.FindAsync(id);
            if (plantilla == null) return false;

            if (plantilla.Activa)
                throw new InvalidOperationException(
                    "No se puede eliminar una plantilla activa. Desactívela primero.");

            // Borrar archivo del disco (patrón: try/catch silencioso)
            try
            {
                var rutaCompleta = Path.Combine(_env.WebRootPath, plantilla.RutaArchivo.TrimStart('/'));
                if (File.Exists(rutaCompleta)) File.Delete(rutaCompleta);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex,
                    "No se pudo borrar el archivo físico de la plantilla {Id} ({Ruta}). Continúa con la baja en BD.",
                    id, plantilla.RutaArchivo);
            }

            // Tokens se borran en cascade por FK
            _context.ExpedientePlantillas.Remove(plantilla);
            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "Plantilla {Id} ({Categoria}) eliminada por {Usuario}",
                id, plantilla.CategoriaSlug, usuarioId);

            return true;
        }

        // ------------------------------------------------------------------------
        // Resolución de plantilla activa + bytes originales
        // ------------------------------------------------------------------------

        public async Task<string?> ObtenerRutaPlantillaActivaAsync(string categoriaSlug)
        {
            var ruta = await _context.ExpedientePlantillas
                .Where(p => p.CategoriaSlug == categoriaSlug && p.Activa)
                .Select(p => p.RutaArchivo)
                .FirstOrDefaultAsync();

            if (string.IsNullOrEmpty(ruta)) return null;

            var rutaFisica = Path.Combine(_env.WebRootPath, ruta.TrimStart('/'));
            return File.Exists(rutaFisica) ? rutaFisica : null;
        }

        public async Task<(byte[] Bytes, string Nombre, string Mime)?> ObtenerBytesOriginalAsync(int id)
        {
            var plantilla = await _context.ExpedientePlantillas.FindAsync(id);
            if (plantilla == null || string.IsNullOrEmpty(plantilla.RutaArchivo)) return null;

            var rutaFisica = Path.Combine(_env.WebRootPath, plantilla.RutaArchivo.TrimStart('/'));
            if (!File.Exists(rutaFisica)) return null;

            var bytes = await File.ReadAllBytesAsync(rutaFisica);
            return (bytes, plantilla.NombreArchivo, plantilla.TipoMime ?? "application/octet-stream");
        }
    }
}