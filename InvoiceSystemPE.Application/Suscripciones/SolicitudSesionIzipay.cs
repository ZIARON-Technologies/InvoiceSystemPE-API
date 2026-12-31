namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Aceptación expresa de las condiciones de una orden inicial para preparar Izipay.</summary>
public sealed record SolicitudSesionIzipay(bool AceptaCondiciones, CondicionesCheckout Condiciones);