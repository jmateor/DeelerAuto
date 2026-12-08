using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Facturapro.Models.Entities
{
    /// <summary>
    /// Registro especializado de Guarda, Custodia y Reposesión de Vehículos por Financieras.
    /// Controla plazos de gracia, condición mecánica (motor), fotografías de entrada y pase a venta.
    /// </summary>
    public class VehiculoCustodiaRegistro
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Vehículo")]
        public int VehiculoId { get; set; }
        public Vehiculo? Vehiculo { get; set; }

        [Required]
        [Display(Name = "Financiera / Entidad")]
        public int FinancieraId { get; set; }
        public Financiera? Financiera { get; set; }

        [StringLength(100)]
        [Display(Name = "Número de Caso / Exp. Legal")]
        public string? NumeroCasoExpediente { get; set; }

        // === Datos del Cliente Deudor / Anterior Titular ===

        [Required(ErrorMessage = "El nombre del cliente/deudor es obligatorio")]
        [StringLength(200)]
        [Display(Name = "Nombre del Deudor")]
        public string ClienteDeudorNombre { get; set; } = string.Empty;

        [StringLength(30)]
        [Display(Name = "Cédula / RNC del Deudor")]
        public string? ClienteDeudorRncCedula { get; set; }

        [StringLength(30)]
        [Display(Name = "Teléfono de Contacto")]
        public string? ClienteDeudorTelefono { get; set; }

        // === Fechas Críticas y Control de Plazos ===

        [Required]
        [Display(Name = "Fecha de Ingreso")]
        public DateTime FechaIngreso { get; set; } = DateTime.Now;

        [Required(ErrorMessage = "La fecha de vencimiento del plazo es obligatoria")]
        [Display(Name = "Fecha Límite de Gracia / Vencimiento")]
        public DateTime FechaVencimientoGracia { get; set; }

        [Display(Name = "Fecha de Liberación Real")]
        public DateTime? FechaLiberacionReal { get; set; }

        /// <summary>
        /// Estados: EnCustodia, PorVencer, VencidoListoParaVenta, DevueltoACliente, ComercializadoEnVenta
        /// </summary>
        [StringLength(30)]
        [Display(Name = "Estado de Custodia")]
        public string EstadoCustodia { get; set; } = "EnCustodia";

        // === Diagnóstico y Condición de Entrada ===

        [Display(Name = "¿El motor prende?")]
        public bool MotorEnciende { get; set; } = true;

        [StringLength(50)]
        [Display(Name = "Condición Mecánica")]
        public string CondicionMecanica { get; set; } = "Operativo"; // Operativo, EnciendeConFalla, NoPrende, FaltaBateria, DanoSevero

        [StringLength(30)]
        [Display(Name = "Nivel de Combustible")]
        public string NivelCombustible { get; set; } = "UnCuarto"; // Vacio, UnCuarto, Medio, TresCuartos, Lleno

        [Display(Name = "Kilometraje de Entrada")]
        public int KilometrajeEntrada { get; set; }

        [Display(Name = "¿Tiene llave original?")]
        public bool TieneLlaveOriginal { get; set; } = true;

        [Display(Name = "¿Tiene copia de llave?")]
        public bool TieneCopiaLlave { get; set; } = false;

        [Display(Name = "¿Tiene matrícula original?")]
        public bool TieneMatriculaOriginal { get; set; } = false;

        [Display(Name = "¿Tiene marbete al día?")]
        public bool TieneMarbeteAlDia { get; set; } = false;

        [Display(Name = "¿Tiene seguro vigente?")]
        public bool TieneSeguroVigente { get; set; } = false;

        // === Costos de Parqueo / Estadía (Si el dealer cobra a la financiera) ===

        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Tarifa Diaria de Parqueo (RD$)")]
        public decimal TarifaDiariaParqueo { get; set; } = 0m;

        // === Ubicación Física ===

        [Required]
        [Display(Name = "Patio / Almacén")]
        public int AlmacenId { get; set; }
        public Almacen? Almacen { get; set; }

        [StringLength(20)]
        [Display(Name = "Fila")]
        public string? Fila { get; set; }

        [StringLength(20)]
        [Display(Name = "Posición / Espacio")]
        public string? Posicion { get; set; }

        // === Galería de Fotografías de Recepción ===

        [StringLength(500)]
        public string? FotoExteriorFrente { get; set; }

        [StringLength(500)]
        public string? FotoExteriorTrasera { get; set; }

        [StringLength(500)]
        public string? FotoExteriorLateralIzq { get; set; }

        [StringLength(500)]
        public string? FotoExteriorLateralDer { get; set; }

        [StringLength(500)]
        public string? FotoInteriorTablero { get; set; }

        [StringLength(500)]
        public string? FotoInteriorAsientos { get; set; }

        [StringLength(500)]
        public string? FotoMotor { get; set; }

        [StringLength(500)]
        public string? FotoActaIncautacion { get; set; }

        // === Observaciones y Usuarios ===

        [StringLength(2000)]
        [Display(Name = "Observaciones de Recepción")]
        public string? ObservacionesRecepcion { get; set; }

        [StringLength(2000)]
        [Display(Name = "Observaciones de Salida / Liberación")]
        public string? ObservacionesLiberacion { get; set; }

        [StringLength(450)]
        [Display(Name = "Recibido por")]
        public string? UsuarioRecibioId { get; set; }

        [StringLength(450)]
        [Display(Name = "Liberado por")]
        public string? UsuarioLiberoId { get; set; }

        // === Propiedades Calculadas ===

        [NotMapped]
        public int DiasTranscurridos => (int)(DateTime.Now.Date - FechaIngreso.Date).TotalDays;

        [NotMapped]
        public int DiasRestantesGracia => (int)(FechaVencimientoGracia.Date - DateTime.Now.Date).TotalDays;

        [NotMapped]
        public bool EstaVencido => EstadoCustodia != "DevueltoACliente" && EstadoCustodia != "ComercializadoEnVenta" && DateTime.Now.Date > FechaVencimientoGracia.Date;

        [NotMapped]
        public bool EstaPorVencer => EstadoCustodia != "DevueltoACliente" && EstadoCustodia != "ComercializadoEnVenta" && !EstaVencido && DiasRestantesGracia <= 5;

        [NotMapped]
        public decimal MontoAcumuladoParqueo => TarifaDiariaParqueo * Math.Max(1, DiasTranscurridos);
    }
}
