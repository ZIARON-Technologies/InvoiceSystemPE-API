namespace InvoiceSystemPE.Domain.Models;

/// <summary>Vigencia configurable para la sesión de prueba de Izipay.</summary>
public sealed class IzipayCheckoutOptions
{
    /// <summary>Sección compartida de configuración de Izipay.</summary>
    public const string Section = "Payments:Izipay";

    /// <summary>Vigencia en minutos; no debe superar el máximo del proveedor.</summary>
    public int SessionMinutes { get; set; }
}