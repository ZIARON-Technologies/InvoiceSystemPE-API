namespace InvoiceSystemPE.Domain.Models;

/// <summary>
/// Respuesta del cliente a un webhook.
/// </summary>
/// <param name="Code">Código HTTP.</param>
/// <param name="Body">Inicio de la respuesta (recortado).</param>
public sealed record WebhookResponse(int Code, string Body)
{
    /// <summary>
    /// El cliente lo recibió (2xx).
    /// </summary>
    public bool Success => Code is >= 200 and <= 299;
}