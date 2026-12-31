using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Interfaces;
using Microsoft.Extensions.Logging;
using System.Security.Cryptography;
using System.Text;

namespace InvoiceSystemPE.Application.Webhooks;

/// <summary>Procesa de forma segura las entregas pendientes de integraciones externas.</summary>
public interface IProcesadorWebhooks
{
    Task<int> ProcesarPendientesAsync(CancellationToken cancellationToken = default);
}

/// <inheritdoc />
public sealed class ProcesadorWebhooks(IRepositorioWebhooks repositorio, IProtectorDatosSensibles protector, IEnvioWebhooks envio, TimeProvider reloj, ILogger<ProcesadorWebhooks> logger) : IProcesadorWebhooks
{
    private const int MaximoIntentos = 8;
    private const int Lote = 50;

    public async Task<int> ProcesarPendientesAsync(CancellationToken cancellationToken = default)
    {
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var entregas = await repositorio.PendientesAsync(ahora, Lote, cancellationToken);
        foreach (var entrega in entregas)
        {
            await EntregarAsync(entrega, ahora, cancellationToken);
        }

        return entregas.Count;
    }

    private async Task EntregarAsync(Domain.Entities.WebhookEntrega entrega, DateTime ahora, CancellationToken cancellationToken)
    {
        try
        {
            var secreto = protector.Desproteger(entrega.Webhook.SecretoProtegido);
            var firma = Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secreto), Encoding.UTF8.GetBytes(entrega.Carga)));
            var cabeceras = new Dictionary<string, string>
            {
                ["X-InvoiceSystem-Event"] = entrega.Evento,
                ["X-InvoiceSystem-Delivery"] = entrega.IdPublico.ToString(),
                ["X-InvoiceSystem-Signature"] = $"sha256={firma}"
            };
            var respuesta = await envio.EnviarAsync(entrega.Webhook.Url, entrega.Carga, cabeceras, cancellationToken);
            entrega.CodigoRespuesta = respuesta.Codigo;
            entrega.Respuesta = Recortar(respuesta.Cuerpo);
            entrega.Intentos++;
            if (respuesta.Exito)
            {
                entrega.Estado = EstadoEntregaWebhook.Entregada;
                entrega.EntregadaEl = ahora;
                entrega.Webhook.UltimaEntregaEl = ahora;
            }
            else
            {
                Reintentar(entrega, ahora);
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or CryptographicException)
        {
            entrega.Intentos++;
            entrega.Respuesta = Recortar(ex.Message);
            Reintentar(entrega, ahora);
            logger.LogWarning(ex, AppResponseMessages.TechnicalLogs.Message018, entrega.IdPublico);
        }

        await repositorio.GuardarCambiosAsync(cancellationToken);
    }

    private static void Reintentar(Domain.Entities.WebhookEntrega entrega, DateTime ahora)
    {
        entrega.Estado = entrega.Intentos >= MaximoIntentos ? EstadoEntregaWebhook.Fallida : EstadoEntregaWebhook.Reintentando;
        entrega.ProximoIntento = entrega.Estado == EstadoEntregaWebhook.Fallida ? null : ahora.AddMinutes(Math.Min(60, 1 << Math.Min(entrega.Intentos, 6)));
    }

    private static string Recortar(string texto)
    {
        if (texto is null || texto.Length <= 2000)
        {
            return texto;
        }

        return texto[..2000];
    }
}