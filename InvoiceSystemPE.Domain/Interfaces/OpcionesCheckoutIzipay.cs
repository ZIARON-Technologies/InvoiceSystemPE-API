namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Vigencia configurable para la sesión de prueba de Izipay.</summary>
public sealed class OpcionesCheckoutIzipay
{
    /// <summary>Sección compartida de configuración de Izipay.</summary>
    public const string Seccion = "Pagos:Izipay";

    /// <summary>Vigencia en minutos; no debe superar el máximo del proveedor.</summary>
    public int MinutosSesion { get; set; }
}