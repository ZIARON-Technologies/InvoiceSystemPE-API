namespace InvoiceSystemPE.Domain.Models;

/// <summary>Límites configurables para la preparación del checkout de prueba.</summary>
public sealed class CheckoutOptions
{
    /// <summary>Sección de configuración.</summary>
    public const string Section = "Payments:Culqi";

    /// <summary>Vigencia máxima en minutos de la intención y de la orden externa.</summary>
    public int ValidityMinutes { get; set; }
}