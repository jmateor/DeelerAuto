using System.ComponentModel.DataAnnotations;

namespace Facturapro.Models.Entities
{
    public static class EstadosTestDrive
    {
        public const string Programado = "Programado";
        public const string EnCurso = "EnCurso";
        public const string Finalizado = "Finalizado";
        public const string Cancelado = "Cancelado";
    }

    /// <summary>
    /// Registro y control de Pruebas de Manejo (Test Drive) con control de odómetro y licencia.
    /// </summary>
    public class VehiculoTestDrive
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Vehículo")]
        public int VehiculoId { get; set; }
        public Vehiculo? Vehiculo { get; set; }

        [Display(Name = "Prospecto (Lead)")]
        public int? LeadId { get; set; }
        public LeadVehiculo? Lead { get; set; }

        [Display(Name = "Cliente")]
        public int? ClienteId { get; set; }
        public Cliente? Cliente { get; set; }

        [Required]
        [StringLength(150)]
        [Display(Name = "Nombre del Conductor")]
        public string NombreConductor { get; set; } = string.Empty;

        [Required]
        [StringLength(30)]
        [Display(Name = "Nº de Licencia de Conducir")]
        public string NumeroLicencia { get; set; } = string.Empty;

        [Display(Name = "Vencimiento de Licencia")]
        [DataType(DataType.Date)]
        public DateTime? VencimientoLicencia { get; set; }

        [StringLength(500)]
        [Display(Name = "Foto / Copia de Licencia")]
        public string? FotoLicenciaUrl { get; set; }

        [Required]
        [Display(Name = "Fecha y Hora de Inicio")]
        public DateTime FechaHoraInicio { get; set; } = DateTime.Now;

        [Display(Name = "Fecha y Hora de Retorno")]
        public DateTime? FechaHoraFin { get; set; }

        [Required]
        [Display(Name = "Kilometraje Inicial")]
        public int KilometrajeInicial { get; set; }

        [Display(Name = "Kilometraje Final")]
        public int? KilometrajeFinal { get; set; }

        [Display(Name = "Kilómetros Recorridos")]
        public int KilometrosRecorridos => (KilometrajeFinal.HasValue && KilometrajeFinal.Value >= KilometrajeInicial)
            ? KilometrajeFinal.Value - KilometrajeInicial : 0;

        [StringLength(20)]
        [Display(Name = "Nivel de Combustible")]
        public string NivelCombustibleInicial { get; set; } = "1/2"; // 1/4, 1/2, 3/4, Full

        [StringLength(450)]
        [Display(Name = "Vendedor Acompañante")]
        public string? VendedorAcompananteId { get; set; }
        public ApplicationUser? VendedorAcompanante { get; set; }

        [Required]
        [StringLength(30)]
        [Display(Name = "Estado")]
        public string Estado { get; set; } = EstadosTestDrive.Programado;

        [Range(1, 5)]
        [Display(Name = "Calificación de Interés (1-5 Estrellas)")]
        public int CalificacionInteres { get; set; } = 5;

        [StringLength(1000)]
        [Display(Name = "Observaciones de la Prueba / Feedback")]
        public string? Observaciones { get; set; }

        [StringLength(500)]
        [Display(Name = "Ruta Carta de Responsabilidad Firmada")]
        public string? CartaResponsabilidadFirmadaUrl { get; set; }

        [Display(Name = "Fecha de Registro")]
        public DateTime FechaRegistro { get; set; } = DateTime.Now;
    }
}
