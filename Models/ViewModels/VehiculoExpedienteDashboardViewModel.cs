namespace Facturapro.Models.ViewModels
{
    /// <summary>
    /// ViewModel del dashboard principal del módulo Expedientes
    /// (<c>/VehiculosExpediente</c>). Lo construye
    /// <c>VehiculoExpedienteService.ObtenerDashboardAsync()</c>.
    /// </summary>
    public class VehiculoExpedienteDashboardViewModel
    {
        public int TotalDocumentos { get; set; }
        public int DocumentosEsteMes { get; set; }
        public int VehiculosConExpediente { get; set; }
        public int CategoriasActivas { get; set; }

        public List<CategoriaExpedienteCard> Categorias { get; set; } = new();
        public List<Entities.VehiculoDocumento> DocumentosRecientes { get; set; } = new();
    }
}
