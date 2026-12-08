using Facturapro.Models.Entities;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace Facturapro.Models.ViewModels
{
    public class ComparativaFinancieraDto
    {
        public int FinancieraId { get; set; }
        public string NombreFinanciera { get; set; } = string.Empty;
        public string? Contacto { get; set; }
        public string? TelefonoContacto { get; set; }
        public string? EmailContacto { get; set; }
        public decimal TasaMensual { get; set; }
        public decimal TasaAnual => TasaMensual * 12m;
        public int PlazoMaximoMeses { get; set; }
        public decimal PorcentajeMaximoFinanciamiento { get; set; }
        public decimal CuotaMensualCalculada { get; set; }
        public decimal TotalAPagar => CuotaMensualCalculada * PlazoMaximoMeses;
        public bool CumpleInicialMinimo { get; set; } = true;
    }

    public class PreEvaluacionFinancieraViewModel
    {
        // ============================================================
        // DATOS DEL CLIENTE / PROSPECTO
        // ============================================================
        [Display(Name = "Cliente Registrado")]
        public int? ClienteId { get; set; }

        [Required(ErrorMessage = "El nombre del cliente es obligatorio")]
        [StringLength(150)]
        [Display(Name = "Nombre Completo del Cliente")]
        public string NombreCliente { get; set; } = string.Empty;

        [StringLength(20)]
        [Display(Name = "Cédula o RNC")]
        public string? CedulaRnc { get; set; }

        [Required(ErrorMessage = "El teléfono o WhatsApp es obligatorio")]
        [StringLength(30)]
        [Display(Name = "Teléfono / WhatsApp")]
        public string TelefonoWhatsapp { get; set; } = string.Empty;

        [StringLength(150)]
        [EmailAddress]
        [Display(Name = "Correo Electrónico")]
        public string? Email { get; set; }

        [Display(Name = "Ingresos Mensuales Demostrables (RD$)")]
        public decimal? IngresosMensuales { get; set; }

        [StringLength(150)]
        [Display(Name = "Lugar de Trabajo / Empresa")]
        public string? LugarTrabajo { get; set; }

        [StringLength(100)]
        [Display(Name = "Ocupación o Cargo")]
        public string? Ocupacion { get; set; }

        // ============================================================
        // DATOS DEL VEHÍCULO
        // ============================================================
        [Display(Name = "Vehículo del Inventario")]
        public int? VehiculoId { get; set; }

        [Display(Name = "Descripción del Vehículo")]
        public string? VehiculoDescripcion { get; set; }

        [Display(Name = "VIN / Chasis")]
        public string? VIN { get; set; }

        [Display(Name = "Año")]
        public int? Anio { get; set; }

        // ============================================================
        // ESTRUCTURA FINANCIERA (PRECIO & INICIAL)
        // ============================================================
        [Required(ErrorMessage = "El precio del vehículo es obligatorio")]
        [Range(1, 100000000, ErrorMessage = "El precio debe ser mayor a 0")]
        [Display(Name = "Precio de Venta del Vehículo (RD$)")]
        public decimal PrecioVehiculo { get; set; } = 900000m;

        [Required(ErrorMessage = "El monto de inicial es obligatorio")]
        [Range(0, 100000000, ErrorMessage = "El inicial no puede ser negativo")]
        [Display(Name = "Monto de Inicial Aportado (RD$)")]
        public decimal MontoInicial { get; set; } = 150000m;

        [Display(Name = "Monto Solicitado a Financiar (RD$)")]
        public decimal MontoAFinanciar => Math.Max(0, PrecioVehiculo - MontoInicial);

        [Display(Name = "% de Inicial")]
        public decimal PorcentajeInicial => PrecioVehiculo > 0
            ? Math.Round((MontoInicial / PrecioVehiculo) * 100m, 2) : 0m;

        [Display(Name = "% a Financiar")]
        public decimal PorcentajeFinanciado => PrecioVehiculo > 0
            ? Math.Round((MontoAFinanciar / PrecioVehiculo) * 100m, 2) : 0m;

        // ============================================================
        // CONDICIONES DE LA FINANCIERA
        // ============================================================
        [Required(ErrorMessage = "Debe seleccionar una financiera")]
        [Display(Name = "Financiera / Banco Aliado")]
        public int FinancieraId { get; set; }
        public string? NombreFinanciera { get; set; }

        [Required]
        [Range(0.1, 10.0, ErrorMessage = "La tasa mensual debe estar entre 0.1% y 10%")]
        [Display(Name = "Tasa de Interés Mensual (%)")]
        public decimal TasaInteresMensual { get; set; } = 1.30m; // Ej: 1.30% mensual

        [Display(Name = "Tasa de Interés Anual (% Anual)")]
        public decimal TasaInteresAnual => Math.Round(TasaInteresMensual * 12m, 2); // Ej: 15.60% anual

        [Required]
        [Range(6, 84, ErrorMessage = "El plazo debe estar entre 6 y 84 meses")]
        [Display(Name = "Plazo de Financiamiento (Meses)")]
        public int PlazoMeses { get; set; } = 48;

        [Display(Name = "Método de Amortización")]
        public string MetodoCalculo { get; set; } = "Frances"; // "Frances" (Cuota Fija Bancaria) o "Flat"

        // ============================================================
        // RESULTADOS DE PRE-EVALUACIÓN CALCULADOS
        // ============================================================
        [Display(Name = "Cuota Mensual Estimada")]
        public decimal CuotaMensualEstimada { get; set; }

        [Display(Name = "Total a Pagar en el Plazo")]
        public decimal TotalAPagar => Math.Round(CuotaMensualEstimada * PlazoMeses, 2);

        [Display(Name = "Total de Intereses")]
        public decimal TotalIntereses => Math.Max(0, TotalAPagar - MontoAFinanciar);

        [Display(Name = "Capacidad de Pago / Relación Cuota-Ingreso (%)")]
        public decimal RelacionCuotaIngreso => (IngresosMensuales.HasValue && IngresosMensuales.Value > 0)
            ? Math.Round((CuotaMensualEstimada / IngresosMensuales.Value) * 100m, 1) : 0m;

        [Display(Name = "Calificación de Viabilidad Crediticia")]
        public string CalificacionViabilidad =>
            (RelacionCuotaIngreso <= 35 && PorcentajeInicial >= 15) ? "Excelente" :
            (RelacionCuotaIngreso <= 45 && PorcentajeInicial >= 10) ? "Aceptable" : "Riesgoso";

        [StringLength(500)]
        [Display(Name = "Observaciones y Notas")]
        public string? Observaciones { get; set; }

        // ============================================================
        // COMPARATIVA DE TODAS LAS FINANCIERAS
        // ============================================================
        public List<ComparativaFinancieraDto> ComparativaFinancieras { get; set; } = new();

        // Listas auxiliares para la vista
        public List<SelectListItem> ClientesList { get; set; } = new();
        public List<SelectListItem> FinancierasList { get; set; } = new();
        public List<Vehiculo> VehiculosDisponibles { get; set; } = new();

        // Acciones ejecutadas desde el form
        public string? AccionEjecutada { get; set; } // "Guardar", "WhatsApp", "Email"
        public string? EnlaceWhatsAppGenerado { get; set; }
        public int? SolicitudIdCreada { get; set; }
    }
}
