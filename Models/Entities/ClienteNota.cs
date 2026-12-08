using System.ComponentModel.DataAnnotations;

namespace Facturapro.Models.Entities
{
    /// <summary>
    /// Mini-timeline del cliente: notas, llamadas, emails, reuniones, etc.
    /// Análogo a <c>VehiculoEvento</c> para vehículos.
    /// </summary>
    public class ClienteNota
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Cliente")]
        public int ClienteId { get; set; }
        public Cliente? Cliente { get; set; }

        [Required]
        [StringLength(50)]
        [Display(Name = "Tipo")]
        public string Tipo { get; set; } = "Nota";   // Nota, Llamada, Email, Reunion, WhatsApp

        [Required]
        [StringLength(2000)]
        [Display(Name = "Descripción")]
        public string Descripcion { get; set; } = string.Empty;

        [StringLength(450)]
        [Display(Name = "Usuario")]
        public string? UsuarioId { get; set; }
        public ApplicationUser? Usuario { get; set; }

        [Display(Name = "Fecha")]
        public DateTime Fecha { get; set; } = DateTime.Now;
    }
}
