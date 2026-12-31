namespace InvoiceSystemPE.Application.Integrations;

/// <summary>
/// La clave completa se muestra exclusivamente al crearla; no se puede recuperar luego.
/// </summary>
public sealed record CreatedApiKey(ApiKeyDetail ApiKey, string Password);