namespace InvoiceSystemPE.Application.Authentication;

/// <summary>Código de seis dígitos de la aplicación autenticadora.</summary>
/// <param name="Code">Código que muestra la aplicación en este momento.</param>
public sealed record MfaCodeRequest(string Code);