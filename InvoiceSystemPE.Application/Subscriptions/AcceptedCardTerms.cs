namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Texto y huella de las condiciones que aceptó el titular.</summary>
public sealed record AcceptedCardTerms(string Version, string Url, string Text, string Fingerprint, DateTime AcceptedAt);