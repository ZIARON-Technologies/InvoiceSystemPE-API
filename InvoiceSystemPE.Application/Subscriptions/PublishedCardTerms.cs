namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Condiciones que el titular debe revisar antes de guardar una tarjeta de prueba.</summary>
public sealed record PublishedCardTerms(string Version, string Url, bool AvailableRecord, string Text, string Fingerprint);