using System.ComponentModel.DataAnnotations;
using Facturapro.Models.Entities;

namespace Facturapro.Models.ViewModels
{
    /// <summary>
    /// ViewModel para el formulario de edición de la ficha técnica de un vehículo.
    /// </summary>
    public class VehiculoEditViewModel
    {
        public int Id { get; set; }

        [Required]
        [StringLength(17, MinimumLength = 17)]
        [Display(Name = "VIN")]
        public string VIN { get; set; } = string.Empty;

        [StringLength(15)]
        [Display(Name = "Placa")]
        public string? Placa { get; set; }

        [Required]
        [Display(Name = "Marca")]
        public int MarcaId { get; set; }

        [Required]
        [Display(Name = "Modelo")]
        public int ModeloId { get; set; }

        [Required]
        [Range(1900, 2100)]
        [Display(Name = "Año")]
        public int Anio { get; set; }

        [Display(Name = "Color")]
        public int? ColorId { get; set; }

        [Display(Name = "Tipo de Vehículo")]
        public int? CategoriaVehiculoId { get; set; }

        [StringLength(50)]
        [Display(Name = "Número de Motor")]
        public string? NumeroMotor { get; set; }

        [StringLength(50)]
        [Display(Name = "Número de Chasis")]
        public string? NumeroChasis { get; set; }

        [StringLength(20)]
        [Display(Name = "Cilindrada")]
        public string? Cilindrada { get; set; }

        [StringLength(30)]
        [Display(Name = "Transmisión")]
        public string? Transmision { get; set; }

        [StringLength(30)]
        [Display(Name = "Combustible")]
        public string? Combustible { get; set; }

        [StringLength(20)]
        [Display(Name = "Tracción")]
        public string? Traccion { get; set; }

        [Range(0, int.MaxValue)]
        [Display(Name = "Kilometraje")]
        public int Kilometraje { get; set; }

        [Range(1, 10)]
        public int? NumeroPuertas { get; set; }

        [Range(1, 50)]
        public int? NumeroPasajeros { get; set; }

        [Required]
        [Display(Name = "Condición")]
        public string Condicion { get; set; } = "Usado";

        [Required]
        [Display(Name = "Origen")]
        public string Origen { get; set; } = "Consignacion";

        [Display(Name = "Proveedor/Consignatario")]
        public int? ProveedorId { get; set; }

        [Display(Name = "Cliente Propietario Anterior")]
        public int? ClientePropietarioId { get; set; }

        [Required]
        [Display(Name = "Sucursal")]
        public int SucursalId { get; set; }

        [Required]
        [Display(Name = "Patio")]
        public int AlmacenId { get; set; }

        [StringLength(10)]
        [Display(Name = "Fila")]
        public string? Fila { get; set; }

        [StringLength(10)]
        [Display(Name = "Posición")]
        public string? Posicion { get; set; }

        [Display(Name = "Fecha de Ingreso")]
        public DateTime FechaIngreso { get; set; }

        [Display(Name = "Fecha Liberación Estimada")]
        public DateTime? FechaLiberacionEstimada { get; set; }

        [Required]
        [Display(Name = "Estado")]
        public string Estado { get; set; } = "Recibido";

        [Display(Name = "Precio de Compra")]
        [DataType(DataType.Currency)]
        public decimal? PrecioCompra { get; set; }

        [Display(Name = "Precio Lista")]
        [DataType(DataType.Currency)]
        public decimal? PrecioLista { get; set; }

        [Display(Name = "Precio Venta Público")]
        [DataType(DataType.Currency)]
        public decimal? PrecioVentaPublico { get; set; }

        [Display(Name = "% Comisión Vendedor")]
        [Range(0, 100)]
        public decimal? PorcentajeComisionVendedor { get; set; }

        [StringLength(2000)]
        [Display(Name = "Notas")]
        public string? NotasGenerales { get; set; }

        // Selects
        public List<Marca> Marcas { get; set; } = new();
        public List<Modelo> Modelos { get; set; } = new();
        public List<Color> Colores { get; set; } = new();
        public List<Categoria> CategoriasVehiculo { get; set; } = new();
        public List<Proveedor> Proveedores { get; set; } = new();
        public List<Cliente> Clientes { get; set; } = new();
        public List<Sucursal> Sucursales { get; set; } = new();
        public List<Almacen> Almacenes { get; set; } = new();
    }
}
