namespace Facturapro.Models.ViewModels.VehiculosReportes
{
    /// <summary>
    /// ViewModel del Reporte Documental del módulo Expedientes.
    /// Lista los documentos generados (ActoVenta, ContratoCompraventa, etc.)
    /// con filtros por período, tipo, vehículo, cliente y usuario.
    /// </summary>
    public class ReporteDocumentalViewModel
    {
        // Filtros (echo desde query)
        public DateTime Desde { get; set; }
        public DateTime Hasta { get; set; }
        public string? TipoDocumento { get; set; }
        public int? VehiculoId { get; set; }
        public int? ClienteId { get; set; }
        public string? UsuarioId { get; set; }

        // Resultados
        public List<ReporteDocumentalItem> Documentos { get; set; } = new();

        // KPIs
        public int TotalDocumentos { get; set; }
        public int TiposDiferentes => PorTipo.Count;
        public Dictionary<string, int> PorTipo { get; set; } = new();
        public List<TopVehiculo> TopVehiculos { get; set; } = new();
        public List<TopUsuario> TopUsuarios { get; set; } = new();
    }

    public class ReporteDocumentalItem
    {
        public int Id { get; set; }
        public DateTime FechaSubida { get; set; }
        public string TipoDocumento { get; set; } = string.Empty;
        public string TipoDocumentoNombre { get; set; } = string.Empty;
        public string TipoDocumentoIcono { get; set; } = "ri-file-line";
        public string TipoDocumentoColor { get; set; } = "bg-secondary";
        public bool TipoImplementado { get; set; } = true;
        public int VehiculoId { get; set; }
        public string VehiculoDescripcion { get; set; } = string.Empty;
        public string VehiculoVIN { get; set; } = string.Empty;
        public int? ClienteId { get; set; }
        public string? ClienteNombre { get; set; }
        public string NombreArchivo { get; set; } = string.Empty;
        public string UsuarioNombre { get; set; } = string.Empty;
    }

    public class TopVehiculo
    {
        public int VehiculoId { get; set; }
        public string Descripcion { get; set; } = string.Empty;
        public string VIN { get; set; } = string.Empty;
        public int Cantidad { get; set; }
    }

    public class TopUsuario
    {
        public string UsuarioId { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public int Cantidad { get; set; }
    }
}
