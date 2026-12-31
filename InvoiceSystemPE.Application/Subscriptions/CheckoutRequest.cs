namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Información que solicita el proveedor para preparar el checkout.</summary>
/// <param name="Phone">Número de contacto del pagador.</param>
/// <param name="AcceptsTerms">Confirmación expresa del propietario.</param>
/// <param name="Terms">Condiciones mostradas y confirmadas por el propietario.</param>
public sealed record CheckoutRequest(string Phone, bool AcceptsTerms, CheckoutTerms Terms);