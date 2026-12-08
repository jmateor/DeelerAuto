using System.ComponentModel.DataAnnotations;

namespace Facturapro.Models.Entities
{
    /// <summary>
    /// Activo depreciable. En el dominio AutoDealer Pro, el caso típico es
    /// un vehículo vendido que pasa a ser activo del comprador (consignación
    /// inversa) o un vehículo que el dealer mantiene como muestra/demo.
    /// También activos de operación (equipos, mobiliarios).
    /// </summary>
    public class ActivoFijo
    {
        public int Id { get; set; }

        [Required]
        [StringLength(200)]
        public string Nombre { get; set; } = string.Empty;

        [StringLength(50)]
        public string? Codigo { get; set; }

        [StringLength(50)]
        public string? Categoria { get; set; } // Vehículo, Mobiliario, Equipo, Otro

        /// <summary>Vehículo asociado (opcional).</summary>
        public int? VehiculoId { get; set; }
        public Vehiculo? Vehiculo { get; set; }

        public DateTime FechaAdquisicion { get; set; } = DateTime.Now;

        [DataType(DataType.Currency)]
        public decimal CostoAdquisicion { get; set; }

        [DataType(DataType.Currency)]
        public decimal ValorResidual { get; set; }

        [Range(1, 50)]
        public int VidaUtilAnios { get; set; } = 5;

        public MetodoDepreciacion Metodo { get; set; } = MetodoDepreciacion.LineaRecta;

        /// <summary>Cuenta contable del activo (subcuenta de Activo).</summary>
        public int? CuentaActivoId { get; set; }
        public CuentaContable? CuentaActivo { get; set; }

        /// <summary>Cuenta de depreciación acumulada (Activo - crédito).</summary>
        public int? CuentaDepreciacionAcumuladaId { get; set; }
        public CuentaContable? CuentaDepreciacionAcumulada { get; set; }

        /// <summary>Cuenta del gasto de depreciación (Gasto).</summary>
        public int? CuentaGastoDepreciacionId { get; set; }
        public CuentaContable? CuentaGastoDepreciacion { get; set; }

        public bool Activo { get; set; } = true;

        [StringLength(500)]
        public string? Notas { get; set; }

        public DateTime FechaCreacion { get; set; } = DateTime.Now;

        public ICollection<DepreciacionMensual> Depreciaciones { get; set; } = new List<DepreciacionMensual>();
    }

    public enum MetodoDepreciacion
    {
        LineaRecta = 1,
        SumaDigitosAnios = 2,
        UnidadesProduccion = 3
    }

    /// <summary>
    /// Depreciación aplicada en un período (mes/año). Constraint UNIQUE sobre
    /// (ActivoFijoId, Anio, Mes) para evitar duplicados.
    /// </summary>
    public class DepreciacionMensual
    {
        public int Id { get; set; }

        public int ActivoFijoId { get; set; }
        public ActivoFijo? ActivoFijo { get; set; }

        public int Anio { get; set; }
        public int Mes { get; set; }

        [DataType(DataType.Currency)]
        public decimal MontoDepreciado { get; set; }

        [DataType(DataType.Currency)]
        public decimal DepreciacionAcumulada { get; set; }

        [DataType(DataType.Currency)]
        public decimal ValorEnLibros { get; set; }

        public int? AsientoContableId { get; set; }
        public AsientoContable? AsientoContable { get; set; }

        public DateTime FechaCalculo { get; set; } = DateTime.Now;
    }
}