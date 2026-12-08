using System.ComponentModel.DataAnnotations;
using Facturapro.Models.Entities;

namespace Facturapro.Models.ViewModels
{
    public class VehiculoSeparacionCrearViewModel
    {
        [Required]
        public int VehiculoId { get; set; }

        public string? VehiculoResumen { get; set; }
        public string? VIN { get; set; }
        public decimal PrecioVentaPublico { get; set; }

        [Required(ErrorMessage = "Debe seleccionar un cliente")]
        [Display(Name = "Cliente")]
        public int ClienteId { get; set; }
        public string? ClienteNombre { get; set; }

        [Required(ErrorMessage = "El monto del abono es obligatorio")]
        [Range(100.00, 100000000.00, ErrorMessage = "El abono debe ser mayor a RD$ 100")]
        [Display(Name = "Monto del Abono (DOP)")]
        public decimal MontoAbono { get; set; }

        [Required(ErrorMessage = "El precio pactado es obligatorio")]
        [Range(100.00, 100000000.00, ErrorMessage = "Precio inválido")]
        [Display(Name = "Precio Total Pactado (DOP)")]
        public decimal PrecioTotalPactado { get; set; }

        [Required]
        [Display(Name = "Método de Pago")]
        public string MetodoPago { get; set; } = "Efectivo";

        [Display(Name = "Referencia / No. de Autorización")]
        public string? ReferenciaPago { get; set; }

        [Required]
        [Display(Name = "Fecha Límite para Completar el Pago")]
        public DateTime FechaLimite { get; set; } = DateTime.Today.AddDays(7);

        [Display(Name = "Términos / Observaciones")]
        public string? Notas { get; set; }

        public List<Cliente> ClientesDisponibles { get; set; } = new();
    }

    public class VehiculoGarantiaEmitirViewModel
    {
        [Required]
        public int VehiculoId { get; set; }
        public string? VehiculoResumen { get; set; }
        public string? VIN { get; set; }

        [Required(ErrorMessage = "Debe seleccionar el cliente")]
        public int ClienteId { get; set; }
        public string? ClienteNombre { get; set; }

        public int? FacturaVentaId { get; set; }

        [Required]
        [Display(Name = "Tipo de Cobertura")]
        public string TipoCobertura { get; set; } = "Motor & Transmisión";

        [Required]
        [Range(1, 60, ErrorMessage = "Meses de garantía inválidos")]
        [Display(Name = "Meses de Garantía")]
        public int MesesGarantia { get; set; } = 3;

        [Required]
        [Range(100, 200000, ErrorMessage = "Kilometraje inválido")]
        [Display(Name = "Límite de Kilometraje (km)")]
        public int KilometrajeLimite { get; set; } = 5000;

        [Display(Name = "Kilometraje al Entregar")]
        public int KilometrajeInicial { get; set; }

        [Required]
        [Display(Name = "Fecha de Inicio")]
        public DateTime FechaInicio { get; set; } = DateTime.Today;

        [Display(Name = "Cláusulas Especiales / Exclusiones")]
        public string? ClausulasEspeciales { get; set; }

        public List<Cliente> ClientesDisponibles { get; set; } = new();
    }

    public class VehiculoGarantiaReclamoViewModel
    {
        [Required]
        public int VehiculoGarantiaId { get; set; }

        public string? NumeroCertificado { get; set; }
        public string? VehiculoResumen { get; set; }
        public string? ClienteNombre { get; set; }

        [Display(Name = "Kilometraje Actual del Vehículo")]
        public int KilometrajeActual { get; set; }

        [Required(ErrorMessage = "Describa la falla reportada por el cliente")]
        [Display(Name = "Falla Reportada")]
        public string FallaReportada { get; set; } = string.Empty;

        [Display(Name = "Diagnóstico Técnico")]
        public string? DiagnosticoTecnico { get; set; }

        [Display(Name = "Taller / Mecánico Asignado")]
        public string? TallerAsignado { get; set; }

        [Display(Name = "Costo Estimado de Reparación (DOP)")]
        public decimal CostoReparacion { get; set; } = 0m;

        [Required]
        [Display(Name = "Imputación del Gasto")]
        public string ImputacionGasto { get; set; } = "GastoDealer"; // GastoDealer, ReclamoAProveedor, NoAplicaCliente

        [Display(Name = "Estado")]
        public string Estado { get; set; } = "Abierto";

        [Display(Name = "Solución / Notas")]
        public string? SolucionAplicada { get; set; }
    }

    public class VentasLeaderboardViewModel
    {
        public int Mes { get; set; } = DateTime.Today.Month;
        public int Anio { get; set; } = DateTime.Today.Year;
        public string NombreMes { get; set; } = string.Empty;

        // Métricas Globales del Concesionario en el Mes
        public int TotalVehiculosVendidosMes { get; set; }
        public decimal TotalFacturadoMes { get; set; }
        public decimal TotalMargenGeneradoMes { get; set; }
        public decimal TotalComisionesDevengadasMes { get; set; }
        public int TotalTestDrivesMes { get; set; }
        public decimal TasaConversionTestDriveVenta { get; set; }

        // Ranking de Vendedores
        public List<VendedorRankingItemViewModel> RankingVendedores { get; set; } = new();

        // Vehículos de stock estancado que requieren atención
        public List<VehiculoAgingItemViewModel> VehiculosStockEstancado { get; set; } = new();
    }

    public class VendedorRankingItemViewModel
    {
        public int Posicion { get; set; }
        public string UsuarioId { get; set; } = string.Empty;
        public string NombreCompleto { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public int UnidadesVendidas { get; set; }
        public decimal MontoFacturado { get; set; }
        public decimal MargenGenerado { get; set; }
        public decimal ComisionesGanadas { get; set; }
        public int MetaUnidades { get; set; }
        public decimal MetaMonto { get; set; }
        public decimal PorcentajeCumplimientoUnidades => MetaUnidades > 0 ? Math.Round((decimal)UnidadesVendidas / MetaUnidades * 100, 1) : 0;
        public decimal BonoGanado { get; set; }
        public bool MetaCumplida => UnidadesVendidas >= MetaUnidades && MetaUnidades > 0;
    }

    public class VehiculoAgingItemViewModel
    {
        public int VehiculoId { get; set; }
        public string VIN { get; set; } = string.Empty;
        public string Resumen { get; set; } = string.Empty;
        public int DiasEnPatio { get; set; }
        public string SemaforoColor => DiasEnPatio <= 30 ? "success" : (DiasEnPatio <= 60 ? "warning" : "danger");
        public string SemaforoTexto => DiasEnPatio <= 30 ? "Fresco" : (DiasEnPatio <= 60 ? "Atención" : "Estancado");
        public decimal CostoTotalReal { get; set; }
        public decimal? PrecioVentaPublico { get; set; }
        public decimal PrecioSugeridoLiquidacion => Math.Round(CostoTotalReal * 1.05m, 2); // 5% sobre costo
        public string? FotoPortada { get; set; }
    }
}
