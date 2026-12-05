namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Límites configurables para la preparación del checkout de prueba.</summary>
public sealed class OpcionesCheckout
{
    /// <summary>Sección de configuración.</summary>
    public const string Seccion = "Pagos:Culqi";

    /// <summary>Vigencia máxima en minutos de la intención y de la orden externa.</summary>
    public int MinutosVigencia { get; set; }
}