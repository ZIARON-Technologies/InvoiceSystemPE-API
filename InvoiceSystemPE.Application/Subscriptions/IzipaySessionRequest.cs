namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Aceptación expresa de las condiciones de una orden inicial para preparar Izipay.</summary>
public sealed record IzipaySessionRequest(bool AcceptsTerms, CheckoutTerms Terms);