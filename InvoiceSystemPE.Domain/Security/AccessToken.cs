namespace InvoiceSystemPE.Domain.Security;

/// <summary>
/// Token de acceso firmado (JWT) y su vencimiento en UTC.
/// </summary>
public sealed record AccessToken(string Token, DateTime Expires);