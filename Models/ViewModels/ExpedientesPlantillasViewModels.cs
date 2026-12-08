using Facturapro.Models.Entities;
using Facturapro.Models.Entities.Enums;
using Facturapro.Services.Vehiculos;
using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace Facturapro.Models.ViewModels
{
    /// <summary>
    /// Vista principal del módulo de plantillas: lista de categorías con
    /// su plantilla activa + cantidad de tokens.
    /// </summary>
    public class ExpedientesPlantillasIndexViewModel
    {
        public List<ExpedientePlantillaListItem> Items { get; set; } = new();
        public List<TipoDocumentoExpedienteCatalog.Metadata> Categorias { get; set; } = new();
    }

    /// <summary>
    /// Form de subida de una nueva plantilla .docx.
    /// </summary>
    public class ExpedientesPlantillasSubirViewModel
    {
        [Required(ErrorMessage = "Debe seleccionar la categoría.")]
        [StringLength(30)]
        public string CategoriaSlug { get; set; } = string.Empty;

        [Required(ErrorMessage = "Debe seleccionar un archivo .docx.")]
        [Display(Name = "Archivo .docx")]
        public IFormFile? Archivo { get; set; }

        [StringLength(1000)]
        [Display(Name = "Descripción (opcional)")]
        public string? Descripcion { get; set; }
    }

    /// <summary>
    /// Fila editable en el POST de Tokens. El binding crea una lista
    /// con los datos del form de tokens.
    /// </summary>
    public class TokenEditPostModel
    {
        public string Token { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public bool Descartado { get; set; }
    }
}
