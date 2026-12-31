namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Versión y ubicación del texto que el titular debe revisar antes de aceptar.</summary>
public sealed record PublishedRenewalTerms(string Version, string Url, bool AvailableAutomaticCharge, string Text, string Fingerprint);