using Facturapro.Data;
using Facturapro.Models;
using Facturapro.Models.Entities;
using Facturapro.Models.Entities.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Controllers
{
    /// <summary>
    /// Base abstracta para los subcontroladores de categorías del módulo Expedientes
    /// (ActoVenta, Contrato, CartaRuta, CartaCompromiso, AcuerdoPago).
    /// Centraliza la carga de listas de documentos y la persistencia en <c>VehiculoDocumento</c>.
    /// </summary>
    public abstract class VehiculosExpedienteCategoriaController : Controller
    {
        protected readonly ApplicationDbContext _context;
        protected readonly UserManager<ApplicationUser> _userManager;

        /// <summary>Slug de la categoría, coincide con <c>VehiculoDocumento.TipoDocumento</c>.</summary>
        protected abstract string SlugCategoria { get; }

        /// <summary>Nombre legible de la categoría para la UI.</summary>
        protected abstract string NombreCategoria { get; }

        /// <summary>Icono RemixIcon de la categoría.</summary>
        protected abstract string IconoCategoria { get; }

        /// <summary>Color CSS de la categoría (success, primary, warning, etc.).</summary>
        protected abstract string ColorCategoria { get; }

        /// <summary>URL del dashboard de la categoría (en <c>Views/...</c>).</summary>
        protected abstract string NombreVista { get; }

        protected VehiculosExpedienteCategoriaController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        /// <summary>
        /// Carga los documentos de la categoría con su vehículo relacionado, paginados.
        /// </summary>
        /// <param name="vehiculoId">Filtro opcional por vehículo.</param>
        /// <param name="page">Página actual (1-based). Default: 1.</param>
        /// <param name="pageSize">Documentos por página. Default: 50, máximo 500.</param>
        /// <returns>Tupla con la lista de documentos y el conteo total sin paginar.</returns>
        protected async Task<(List<VehiculoDocumento> Items, int Total)> ListarDocumentosAsync(
            int? vehiculoId = null,
            int page = 1,
            int pageSize = 50)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 50;
            if (pageSize > 500) pageSize = 500;  // Cap defensivo

            var q = _context.VehiculoDocumentos
                .Where(d => d.TipoDocumento == SlugCategoria);

            if (vehiculoId.HasValue)
                q = q.Where(d => d.VehiculoId == vehiculoId.Value);

            var total = await q.CountAsync();

            var items = await q
                .Include(d => d.Vehiculo!).ThenInclude(v => v.Marca)
                .Include(d => d.Vehiculo!).ThenInclude(v => v.Modelo)
                .OrderByDescending(d => d.FechaSubida)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, total);
        }

        /// <summary>Persiste el documento generado en BD (la escritura en disco la hace el caller).</summary>
        protected async Task<int> PersistirDocumentoAsync(
            int vehiculoId,
            byte[] bytes,
            string nombreArchivo,
            string usuarioId,
            string? notas = null,
            int? clienteId = null)
        {
            // Ruta de almacenamiento: wwwroot/uploads/vehiculos/expediente/{vehiculoId}/{guid}{ext}
            var vehiculo = await _context.Vehiculos.FindAsync(vehiculoId);
            if ((!clienteId.HasValue || clienteId.Value <= 0) && vehiculo?.ClientePropietarioId.HasValue == true)
            {
                clienteId = vehiculo.ClientePropietarioId.Value;
            }

            var vinFolder = vehiculo?.VIN ?? $"vehiculo-{vehiculoId}";
            var ext = Path.GetExtension(nombreArchivo);
            if (string.IsNullOrEmpty(ext)) ext = ".docx";

            var folderWeb = Path.Combine("uploads", "vehiculos", "expediente", vinFolder);
            var folderFs = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", folderWeb);
            Directory.CreateDirectory(folderFs);

            var filename = $"{Guid.NewGuid()}{ext}";
            var rutaFisica = Path.Combine(folderFs, filename);
            await System.IO.File.WriteAllBytesAsync(rutaFisica, bytes);

            var userIdOrNull = string.IsNullOrWhiteSpace(usuarioId) ? null : usuarioId;

            var doc = new VehiculoDocumento
            {
                VehiculoId = vehiculoId,
                ClienteId = clienteId > 0 ? clienteId : null,
                TipoDocumento = SlugCategoria,
                NombreArchivo = nombreArchivo,
                RutaArchivo = $"/{folderWeb.Replace('\\', '/')}/{filename}",
                TipoMime = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                TamanoBytes = bytes.LongLength,
                SubidoPorId = userIdOrNull,
                FechaSubida = DateTime.Now,
                Notas = notas
            };
            _context.VehiculoDocumentos.Add(doc);
            await _context.SaveChangesAsync();

            // Registrar en el timeline del vehículo
            var evento = new VehiculoEvento
            {
                VehiculoId = vehiculoId,
                TipoEvento = TipoEventoVehiculo.DocumentoGenerado,
                Descripcion = $"Documento generado: {NombreCategoria} — {nombreArchivo}",
                UsuarioId = userIdOrNull,
                Fecha = DateTime.Now,
                VisibleEnExpediente = true
            };
            _context.VehiculoEventos.Add(evento);
            await _context.SaveChangesAsync();

            // Si hay cliente asociado, registrar también en el timeline del cliente
            if (clienteId.HasValue && clienteId.Value > 0)
            {
                var clienteEvento = new ClienteEvento
                {
                    ClienteId = clienteId.Value,
                    TipoEvento = ClienteEvento.Tipos.DocumentoVentaGenerado,
                    Descripcion = $"{NombreCategoria} generado para el vehículo {vehiculo?.VIN ?? vehiculoId.ToString()}",
                    UsuarioId = userIdOrNull,
                    Fecha = DateTime.Now
                };
                _context.ClienteEventos.Add(clienteEvento);
                await _context.SaveChangesAsync();
            }

            return doc.Id;
        }

        /// <summary>
        /// Muestra la vista de visualización e impresión para un documento generado.
        /// </summary>
        public async Task<IActionResult> Imprimir(int id, bool autoPrint = false)
        {
            var doc = await _context.VehiculoDocumentos
                .Include(d => d.Vehiculo!).ThenInclude(v => v.Marca)
                .Include(d => d.Vehiculo!).ThenInclude(v => v.Modelo)
                .Include(d => d.Vehiculo!).ThenInclude(v => v.Color)
                .Include(d => d.Vehiculo!).ThenInclude(v => v.Sucursal)
                .Include(d => d.Cliente)
                .FirstOrDefaultAsync(d => d.Id == id);

            if (doc == null)
            {
                TempData["Error"] = "Documento no encontrado.";
                return RedirectToAction("Index");
            }

            var cliente = doc.Cliente;
            if (cliente == null && doc.ClienteId.HasValue && doc.ClienteId.Value > 0)
            {
                cliente = await _context.Clientes.FindAsync(doc.ClienteId.Value);
            }
            if (cliente == null && doc.Vehiculo?.ClientePropietarioId.HasValue == true)
            {
                cliente = await _context.Clientes.FindAsync(doc.Vehiculo.ClientePropietarioId.Value);
            }

            var empresa = await _context.ConfiguracionEmpresas.FirstOrDefaultAsync();

            string htmlContenido = string.Empty;
            if (!string.IsNullOrEmpty(doc.RutaArchivo))
            {
                var rutaFisica = Path.Combine(
                    Directory.GetCurrentDirectory(),
                    "wwwroot",
                    doc.RutaArchivo.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));

                if (System.IO.File.Exists(rutaFisica))
                {
                    var bytes = await System.IO.File.ReadAllBytesAsync(rutaFisica);
                    htmlContenido = Facturapro.Services.Vehiculos.DocumentoHtmlRenderer.ConvertDocxToHtml(bytes);
                }
            }

            var vm = new Facturapro.Models.ViewModels.DocumentoExpedientePrintViewModel
            {
                Documento = doc,
                Vehiculo = doc.Vehiculo,
                Cliente = cliente,
                Empresa = empresa,
                TituloDocumento = NombreCategoria,
                SlugCategoria = SlugCategoria,
                ColorCategoria = ColorCategoria,
                IconoCategoria = IconoCategoria,
                HtmlContenido = htmlContenido,
                AutoPrint = autoPrint,
                UrlVolver = Url.Action("Index", new { vehiculoId = doc.VehiculoId })
            };

            return View("~/Views/VehiculosExpediente/Imprimir.cshtml", vm);
        }

        /// <summary>Lee los bytes de un documento persistido.</summary>
        protected async Task<(byte[] Bytes, string Nombre, string Mime)?> LeerDocumentoAsync(int documentoId)
        {
            var doc = await _context.VehiculoDocumentos.FindAsync(documentoId);
            if (doc == null || string.IsNullOrEmpty(doc.RutaArchivo)) return null;

            var rutaFisica = Path.Combine(
                Directory.GetCurrentDirectory(),
                "wwwroot",
                doc.RutaArchivo.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));

            if (!System.IO.File.Exists(rutaFisica)) return null;

            var bytes = await System.IO.File.ReadAllBytesAsync(rutaFisica);
            return (bytes, doc.NombreArchivo, doc.TipoMime ?? "application/octet-stream");
        }

        protected async Task<bool> EliminarDocumentoAsync(int documentoId, string usuarioId)
        {
            var doc = await _context.VehiculoDocumentos.FindAsync(documentoId);
            if (doc == null) return false;

            // Borrar del disco
            if (!string.IsNullOrEmpty(doc.RutaArchivo))
            {
                try
                {
                    var rutaFisica = Path.Combine(
                        Directory.GetCurrentDirectory(),
                        "wwwroot",
                        doc.RutaArchivo.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
                    if (System.IO.File.Exists(rutaFisica))
                        System.IO.File.Delete(rutaFisica);
                }
                catch { /* swallow IO error */ }
            }

            _context.VehiculoDocumentos.Remove(doc);
            await _context.SaveChangesAsync();

            var evento = new VehiculoEvento
            {
                VehiculoId = doc.VehiculoId,
                TipoEvento = TipoEventoVehiculo.DocumentoEliminado,
                Descripcion = $"Documento eliminado: {doc.TipoDocumento} — {doc.NombreArchivo}",
                UsuarioId = usuarioId,
                Fecha = DateTime.Now,
                VisibleEnExpediente = true
            };
            _context.VehiculoEventos.Add(evento);
            await _context.SaveChangesAsync();

            return true;
        }

        /// <summary>
        /// Obtiene la lista de vehículos activos para los formularios de generación de expedientes.
        /// </summary>
        protected async Task<List<Vehiculo>> ListarVehiculosAsync(int? vehiculoId = null)
        {
            return await _context.Vehiculos
                .Include(v => v.Marca)
                .Include(v => v.Modelo)
                .Include(v => v.Color)
                .Include(v => v.Almacen)
                .Where(v => v.Activo)
                .OrderBy(v => v.Marca!.Nombre).ThenBy(v => v.Modelo!.Nombre)
                .Take(300)
                .ToListAsync();
        }

        /// <summary>
        /// Obtiene la lista de clientes activos para los formularios de generación de expedientes.
        /// </summary>
        protected async Task<List<Cliente>> ListarClientesAsync()
        {
            return await _context.Clientes
                .Where(c => c.Activo)
                .OrderBy(c => c.Nombre)
                .Take(300)
                .ToListAsync();
        }
    }
}

