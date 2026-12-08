using Facturapro.Data;
using Facturapro.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Services.Contabilidad
{
    /// <summary>
    /// Carga idempotentemente las 80 cuentas madre DGII desde
    /// <c>wwwroot/plantillas/cuentas_dgii.txt</c>. Se ejecuta una sola vez
    /// en el arranque de la aplicación (<c>Program.cs</c>) y vuelve a ser
    /// seguro si el archivo crece (no duplica por código existente).
    ///
    /// Cada línea del archivo tiene el formato:
    ///   <c>codigo|nombre|tipo|nivel</c>
    /// donde:
    ///   <list type="bullet">
    ///     <item><c>codigo</c>: "1101" (madre) o "1101.01" (subcuenta nivel 2).</item>
    ///     <item><c>nombre</c>: texto libre.</item>
    ///     <item><c>tipo</c>: 1=Activo, 2=Pasivo, 3=Patrimonio, 4=Ingreso, 5=Gasto.</item>
    ///     <item><c>nivel</c>: 1 (madre) o 2 (subcuenta).</item>
    ///   </list>
    /// </summary>
    public interface IPlanCuentasDGIISeedService
    {
        Task<int> SeedAsync();
        Task<int> ContarCuentasAsync();
    }

    public class PlanCuentasDGIISeedService : IPlanCuentasDGIISeedService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<PlanCuentasDGIISeedService> _logger;
        private readonly IWebHostEnvironment _env;

        public PlanCuentasDGIISeedService(
            ApplicationDbContext context,
            ILogger<PlanCuentasDGIISeedService> logger,
            IWebHostEnvironment env)
        {
            _context = context;
            _logger = logger;
            _env = env;
        }

        public async Task<int> ContarCuentasAsync()
        {
            return await _context.CuentasContables.CountAsync();
        }

        public async Task<int> SeedAsync()
        {
            var path = Path.Combine(_env.WebRootPath ?? _env.ContentRootPath, "plantillas", "cuentas_dgii.txt");
            if (!File.Exists(path))
            {
                _logger.LogWarning("No se encontró el archivo de plan de cuentas en {Path}", path);
                return 0;
            }

            // Cachear TODAS las cuentas existentes al inicio (madres + subcuentas)
            // para no duplicar códigos en re-seeds.
            var existentes = await _context.CuentasContables
                .ToDictionaryAsync(c => c.Codigo, c => c);

            // Parsear el archivo en dos listas: madres (nivel 1) y subcuentas (nivel 2).
            // La FK es same-table, así que necesitamos persistir las madres primero
            // para que sus Ids estén en BD antes de referenciarlas.
            var madresParaInsertar = new List<CuentaContable>();
            var subcuentasParaInsertar = new List<(string Codigo, string Nombre, TipoCuentaContable Tipo, int Nivel, string CodigoMadre)>();

            foreach (var raw in await File.ReadAllLinesAsync(path))
            {
                var line = raw.Trim();
                if (string.IsNullOrEmpty(line) || line.StartsWith("#")) continue;

                var parts = line.Split('|');
                if (parts.Length < 4) continue;

                var codigo = parts[0].Trim();
                var nombre = parts[1].Trim();
                if (!int.TryParse(parts[2].Trim(), out int tipoInt)) continue;
                if (!int.TryParse(parts[3].Trim(), out int nivel)) continue;
                var tipo = (TipoCuentaContable)tipoInt;

                if (existentes.ContainsKey(codigo)) continue;

                if (nivel == 1 || !codigo.Contains('.'))
                {
                    madresParaInsertar.Add(new CuentaContable
                    {
                        Codigo = codigo,
                        Nombre = nombre,
                        Tipo = tipo,
                        Nivel = 1,
                        CuentaPadreId = null,
                        Saldo = 0m,
                        Activo = true
                    });
                }
                else
                {
                    var codigoMadre = codigo.Split('.')[0];
                    subcuentasParaInsertar.Add((codigo, nombre, tipo, nivel, codigoMadre));
                }
            }

            int insertadas = 0;

            // Pasada 1: insertar solo las madres (sin CuentaPadreId para que EF
            // les asigne Ids antes de que las subcuentas las referencien).
            if (madresParaInsertar.Count > 0)
            {
                _context.CuentasContables.AddRange(madresParaInsertar);
                await _context.SaveChangesAsync();
                insertadas += madresParaInsertar.Count;

                // Refrescar el diccionario con los Ids reales de BD.
                foreach (var m in madresParaInsertar)
                    existentes[m.Codigo] = m;
            }

            // Pasada 2: insertar subcuentas con CuentaPadreId resuelto contra BD.
            foreach (var (codigo, nombre, tipo, nivel, codigoMadre) in subcuentasParaInsertar)
            {
                int? cuentaPadreId = null;
                if (existentes.TryGetValue(codigoMadre, out var madre) && madre.Id > 0)
                    cuentaPadreId = madre.Id;

                var subcuenta = new CuentaContable
                {
                    Codigo = codigo,
                    Nombre = nombre,
                    Tipo = tipo,
                    Nivel = nivel,
                    CuentaPadreId = cuentaPadreId,
                    Saldo = 0m,
                    Activo = true
                };

                _context.CuentasContables.Add(subcuenta);
                existentes[codigo] = subcuenta;
                insertadas++;
            }

            if (subcuentasParaInsertar.Count > 0)
            {
                await _context.SaveChangesAsync();
            }

            if (insertadas > 0)
            {
                _logger.LogInformation(
                    "Plan de cuentas DGII: {Insertadas} cuentas creadas ({Madres} madres + {Sub} subcuentas).",
                    insertadas, madresParaInsertar.Count, subcuentasParaInsertar.Count);
            }

            return insertadas;
        }
    }
}