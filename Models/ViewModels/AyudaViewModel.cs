using System.ComponentModel.DataAnnotations;

namespace Facturapro.Models.ViewModels
{
    /// <summary>
    /// Tarjeta individual del Centro de Ayuda.
    /// Representa una funcionalidad del sistema con su guía paso a paso.
    /// </summary>
    public class AyudaTarjetaViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string Titulo { get; set; } = string.Empty;
        public string DescripcionCorta { get; set; } = string.Empty;
        public string Icono { get; set; } = "ri-booklet-line";
        public string Categoria { get; set; } = string.Empty;
        public string CategoriaSlug { get; set; } = string.Empty;
        public string ModuloDestino { get; set; } = string.Empty;
        public string ControladorDestino { get; set; } = string.Empty;
        public string AccionDestino { get; set; } = "Index";
        public string ColorAcento { get; set; } = "primary";
        public int TiempoEstimadoMinutos { get; set; } = 5;
        public string Nivel { get; set; } = "Básico";
        public List<AyudaPasoViewModel> Pasos { get; set; } = new();
        public List<AyudaPreguntaFrecuente> PreguntasFrecuentes { get; set; } = new();
        public List<string> Etiquetas { get; set; } = new();
    }

    public class AyudaPasoViewModel
    {
        public int Numero { get; set; }
        public string Titulo { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public string? Tip { get; set; }
    }

    public class AyudaPreguntaFrecuente
    {
        public string Pregunta { get; set; } = string.Empty;
        public string Respuesta { get; set; } = string.Empty;
    }

    /// <summary>
    /// ViewModel principal del Centro de Ayuda.
    /// Usado por Index y Detalle.
    /// </summary>
    public class AyudaViewModel
    {
        public List<AyudaTarjetaViewModel> Tarjetas { get; set; } = new();
        public List<AyudaCategoriaViewModel> Categorias { get; set; } = new();
        public string? BusquedaActual { get; set; }
        public string? CategoriaActual { get; set; }
        public int TotalResultados => Tarjetas.Count;
    }

    public class AyudaCategoriaViewModel
    {
        public string Nombre { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
        public string Icono { get; set; } = string.Empty;
        public string Color { get; set; } = "primary";
        public int Cantidad { get; set; }
    }
}
