namespace InvoiceSystemPE.Application.Authentication;

/// <summary>Códigos de recuperación recién generados. Se muestran una sola vez: la API guarda solo su hash.</summary>
/// <param name="Codes">Códigos de un solo uso, con el formato <c>ABCDE-FGHJK</c>.</param>
public sealed record GeneratedRecoveryCodes(IReadOnlyList<string> Codes);