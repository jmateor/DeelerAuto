using Microsoft.AspNetCore.Http;
using Facturapro.Services.Vehiculos;

namespace Facturapro.Models.ViewModels;

/// <summary>Evidencia fotográfica del estado físico al ingresar una unidad al inventario.</summary>
public class FotosRecepcionViewModel
{
    public IFormFile? Frente { get; set; }
    public IFormFile? Trasera { get; set; }
    public IFormFile? LateralIzquierdo { get; set; }
    public IFormFile? LateralDerecho { get; set; }
    public IFormFile? Tablero { get; set; }
    public IFormFile? Asientos { get; set; }
    public IFormFile? Motor { get; set; }

    /// <summary>Asocia cada archivo con su campo y descripción para conservar su propósito en el expediente.</summary>
    public IEnumerable<(string Campo, string Descripcion, IFormFile? Archivo)> Archivos()
    {
        yield return (nameof(Frente), "Recepción · exterior frente", Frente);
        yield return (nameof(Trasera), "Recepción · exterior trasera", Trasera);
        yield return (nameof(LateralIzquierdo), "Recepción · lateral izquierdo", LateralIzquierdo);
        yield return (nameof(LateralDerecho), "Recepción · lateral derecho", LateralDerecho);
        yield return (nameof(Tablero), "Recepción · interior tablero y kilometraje", Tablero);
        yield return (nameof(Asientos), "Recepción · interior y asientos", Asientos);
        yield return (nameof(Motor), "Recepción · compartimiento del motor", Motor);
    }

    /// <summary>Valida todas las evidencias antes de registrar el ingreso o procesar el pago.</summary>
    public IEnumerable<(string Campo, string Error)> Validar()
    {
        foreach (var foto in Archivos())
        {
            string? error = null;
            try { VehiculoFotoService.ValidarArchivo(foto.Archivo); }
            catch (InvalidOperationException ex) { error = ex.Message; }
            if (error != null) yield return (foto.Campo, error);
        }
    }
}
