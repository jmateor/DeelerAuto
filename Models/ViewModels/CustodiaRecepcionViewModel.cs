using System.ComponentModel.DataAnnotations;
using Facturapro.Models.Entities;
using Microsoft.AspNetCore.Http;

namespace Facturapro.Models.ViewModels
{
    public class CustodiaRecepcionViewModel
    {
        public int? VehiculoExistenteId { get; set; }

        // === Identificación del Vehículo ===

        [Required(ErrorMessage = "El VIN es obligatorio (17 caracteres)")]
        [StringLength(17, MinimumLength = 17, ErrorMessage = "El VIN debe tener exactamente 17 caracteres")]
        public string VIN { get; set; } = string.Empty;

        [StringLength(15)]
        public string? Placa { get; set; }

        [Required(ErrorMessage = "Debe seleccionar una marca")]
        public int MarcaId { get; set; }

        [Required(ErrorMessage = "Debe seleccionar un modelo")]
        public int ModeloId { get; set; }

        [Required(ErrorMessage = "El año es obligatorio")]
        [Range(1900, 2100, ErrorMessage = "Año inválido")]
        public int Anio { get; set; } = DateTime.Now.Year;

        public int? ColorId { get; set; }

        public string? Transmision { get; set; } = "Automatica";
        public string? Combustible { get; set; } = "Gasolina";
        public int Kilometraje { get; set; }

        // === Datos de la Financiera y Expediente Legal ===

        [Required(ErrorMessage = "Debe seleccionar la financiera propietaria de la garantía")]
        [Display(Name = "Financiera")]
        public int FinancieraId { get; set; }

        [StringLength(100)]
        [Display(Name = "Número de Caso / Exp. Legal")]
        public string? NumeroCasoExpediente { get; set; }

        [Required(ErrorMessage = "El nombre del cliente/deudor es obligatorio")]
        [StringLength(200)]
        [Display(Name = "Nombre del Cliente Deudor")]
        public string ClienteDeudorNombre { get; set; } = string.Empty;

        [StringLength(30)]
        [Display(Name = "Cédula / RNC")]
        public string? ClienteDeudorRncCedula { get; set; }

        [StringLength(30)]
        [Display(Name = "Teléfono de Contacto")]
        public string? ClienteDeudorTelefono { get; set; }

        // === Fechas Críticas ===

        [Required]
        [Display(Name = "Fecha de Ingreso")]
        public DateTime FechaIngreso { get; set; } = DateTime.Now;

        [Required(ErrorMessage = "La fecha de vencimiento es obligatoria")]
        [Display(Name = "Fecha Límite de Pago / Vencimiento")]
        public DateTime FechaVencimientoGracia { get; set; } = DateTime.Now.AddDays(15);

        // === Diagnóstico Mecánico y Condiciones ===

        [Display(Name = "¿El motor prende?")]
        public bool MotorEnciende { get; set; } = true;

        [Required]
        [Display(Name = "Condición Mecánica")]
        public string CondicionMecanica { get; set; } = "Operativo";

        [Required]
        [Display(Name = "Nivel de Combustible")]
        public string NivelCombustible { get; set; } = "UnCuarto";

        public bool TieneLlaveOriginal { get; set; } = true;
        public bool TieneCopiaLlave { get; set; } = false;
        public bool TieneMatriculaOriginal { get; set; } = false;
        public bool TieneMarbeteAlDia { get; set; } = false;
        public bool TieneSeguroVigente { get; set; } = false;

        [Display(Name = "Tarifa Diaria de Parqueo (RD$)")]
        public decimal TarifaDiariaParqueo { get; set; } = 0m;

        // === Ubicación en Patio ===

        [Required(ErrorMessage = "Debe asignar un patio/almacén")]
        public int AlmacenId { get; set; }

        [StringLength(20)]
        public string? Fila { get; set; }

        [StringLength(20)]
        public string? Posicion { get; set; }

        [StringLength(2000)]
        public string? ObservacionesRecepcion { get; set; }

        // === Archivos de Fotos ===

        public IFormFile? FotoExteriorFrenteFile { get; set; }
        public IFormFile? FotoExteriorTraseraFile { get; set; }
        public IFormFile? FotoExteriorLateralIzqFile { get; set; }
        public IFormFile? FotoExteriorLateralDerFile { get; set; }
        public IFormFile? FotoInteriorTableroFile { get; set; }
        public IFormFile? FotoInteriorAsientosFile { get; set; }
        public IFormFile? FotoMotorFile { get; set; }
        public IFormFile? FotoActaIncautacionFile { get; set; }

        /// <summary>Evidencias obligatorias de las condiciones del vehículo, compartidas con los otros tipos de recepción.</summary>
        public FotosRecepcionViewModel FotosCondicion() => new()
        {
            Frente = FotoExteriorFrenteFile, Trasera = FotoExteriorTraseraFile,
            LateralIzquierdo = FotoExteriorLateralIzqFile, LateralDerecho = FotoExteriorLateralDerFile,
            Tablero = FotoInteriorTableroFile, Asientos = FotoInteriorAsientosFile, Motor = FotoMotorFile
        };

        // Listas auxiliares para los selects
        public List<Marca> MarcasDisponibles { get; set; } = new();
        public List<Modelo> ModelosDisponibles { get; set; } = new();
        public List<Color> ColoresDisponibles { get; set; } = new();
        public List<Financiera> FinancierasDisponibles { get; set; } = new();
        public List<Almacen> AlmacenesDisponibles { get; set; } = new();
    }
}
