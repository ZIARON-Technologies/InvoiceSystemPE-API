namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Envía el aviso de un webhook a la URL del cliente. La implementación solo se conecta a direcciones públicas, no
/// sigue redirecciones y limita el tiempo de espera y el tamaño de la respuesta que guarda.
/// </summary>
public interface IEnvioWebhooks
{
    /// <summary>
    /// Envía la carga por POST.
    /// </summary>
    /// <param name="url">URL HTTPS del cliente.</param>
    /// <param name="carga">JSON del evento.</param>
    /// <param name="cabeceras">Cabeceras propias (evento, entrega y firma).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Código HTTP y el inicio de la respuesta.</returns>
    /// <exception cref="HttpRequestException">Si no se pudo conectar o la dirección no es pública.</exception>
    Task<RespuestaWebhook> EnviarAsync(string url, string carga, IReadOnlyDictionary<string, string> cabeceras, CancellationToken cancellationToken = default);
}

/// <summary>
/// Respuesta del cliente a un webhook.
/// </summary>
/// <param name="Codigo">Código HTTP.</param>
/// <param name="Cuerpo">Inicio de la respuesta (recortado).</param>
public sealed record RespuestaWebhook(int Codigo, string Cuerpo)
{
    /// <summary>
    /// El cliente lo recibió (2xx).
    /// </summary>
    public bool Exito => Codigo is >= 200 and <= 299;
}