using InvoiceSystemPE.Domain.Models;
namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Envía el aviso de un webhook a la URL del cliente. La implementación solo se conecta a direcciones públicas, no
/// sigue redirecciones y limita el tiempo de espera y el tamaño de la respuesta que guarda.
/// </summary>
public interface IWebhookSender
{
    /// <summary>
    /// Envía la carga por POST.
    /// </summary>
    /// <param name="url">URL HTTPS del cliente.</param>
    /// <param name="load">JSON del evento.</param>
    /// <param name="headers">Cabeceras propias (evento, entrega y firma).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Código HTTP y el inicio de la respuesta.</returns>
    /// <exception cref="HttpRequestException">Si no se pudo conectar o la dirección no es pública.</exception>
    Task<WebhookResponse> SendAsync(string url, string load, IReadOnlyDictionary<string, string> headers, CancellationToken cancellationToken = default);
}