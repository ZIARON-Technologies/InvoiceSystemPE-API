namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Información que solicita el proveedor para preparar el checkout.</summary>
/// <param name="Telefono">Número de contacto del pagador.</param>
/// <param name="AceptaCondiciones">Confirmación expresa del propietario.</param>
/// <param name="Condiciones">Condiciones mostradas y confirmadas por el propietario.</param>
public sealed record SolicitudCheckout(string Telefono, bool AceptaCondiciones, CondicionesCheckout Condiciones);