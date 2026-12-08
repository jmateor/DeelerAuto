using System.ComponentModel.DataAnnotations;
using Facturapro.Models.Entities;

namespace Facturapro.Models.ViewModels
{
    /// <summary>
    /// ViewModel para el formulario de Recepción de un vehículo nuevo.
    /// </summary>
    public class VehiculoRecepcionViewModel
    {
        public FotosRecepcionViewModel FotosRecepcion { get; set; } = new();

        // === Identidad ===
        [Required(ErrorMessage = "El VIN es obligatorio")]
        [StringLength(17, MinimumLength = 17, ErrorMessage = "El VIN debe tener exactamente 17 caracteres")]
        [Display(Name = "VIN")]
        public string VIN { get; set; } = string.Empty;

        [StringLength(15)]
        [Display(Name = "Placa")]
        public string? Placa { get; set; }

        [Required(ErrorMessage = "La marca es obligatoria")]
        [Display(Name = "Marca")]
        public int MarcaId { get; set; }

        [Required(ErrorMessage = "El modelo es obligatorio")]
        [Display(Name = "Modelo")]
        public int ModeloId { get; set; }

        [Required(ErrorMessage = "El año es obligatorio")]
        [Range(1900, 2100, ErrorMessage = "Año fuera de rango")]
        [Display(Name = "Año")]
        public int Anio { get; set; } = DateTime.Now.Year;

        [Display(Name = "Color")]
        public int? ColorId { get; set; }

        [Display(Name = "Tipo de Vehículo")]
        public int? CategoriaVehiculoId { get; set; }

        // === Datos mecánicos ===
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
        [Display(Name = "Nº Puertas")]
        public int? NumeroPuertas { get; set; }

        [Range(1, 50)]
        [Display(Name = "Nº Pasajeros")]
        public int? NumeroPasajeros { get; set; }

        // === Origen ===
        [Required]
        [Display(Name = "Condición")]
        public string Condicion { get; set; } = "Usado";

        [Required]
        [Display(Name = "Origen")]
        public string Origen { get; set; } = "CompraDirecta";

        [Display(Name = "Proveedor/Consignatario")]
        public int? ProveedorId { get; set; }

        [Display(Name = "Cliente Propietario Anterior")]
        public int? ClientePropietarioId { get; set; }

        // === Ubicación ===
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
        public DateTime FechaIngreso { get; set; } = DateTime.Now;

        [Display(Name = "Fecha Liberación Estimada")]
        public DateTime? FechaLiberacionEstimada { get; set; }

        // === Precios ===
        [Display(Name = "Precio de Compra")]
        [DataType(DataType.Currency)]
        public decimal? PrecioCompra { get; set; }

        [StringLength(2000)]
        [Display(Name = "Notas Generales")]
        public string? NotasGenerales { get; set; }

        // === Selects para dropdowns ===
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
