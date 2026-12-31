using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Interfaces;
using Microsoft.Extensions.Logging;
using System.Security.Cryptography;
using System.Text;

namespace InvoiceSystemPE.Application.Webhooks;

/// <summary>Procesa de forma segura las entregas pendientes de integraciones externas.</summary>
public sealed class WebhookProcessor(IWebhookRepository webhookRepository, ISensitiveDataProtector protector, IWebhookSender submission, TimeProvider clock, ILogger<WebhookProcessor> logger) : IWebhookProcessor
{
    private const int MaxAttempts = 8;
    private const int Batch = 50;

    /// <summary>Entrega los webhooks pendientes y reprograma los que fallan.</summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Una tarea que termina al procesar el lote.</returns>
    public async Task<int> ProcessPendingAsync(CancellationToken cancellationToken = default)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var deliveries = await webhookRepository.PendingAsync(now, Batch, cancellationToken);
        foreach (var delivery in deliveries)
        {
            await DeliverAsync(delivery, now, cancellationToken);
        }

        return deliveries.Count;
    }

    private async Task DeliverAsync(Domain.Entities.WebhookDelivery delivery, DateTime now, CancellationToken cancellationToken)
    {
        try
        {
            var secret = protector.Unprotect(delivery.Webhook.ProtectedSecret);
            var signature = Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(delivery.Load)));
            var headers = new Dictionary<string, string>
            {
                ["X-InvoiceSystem-Event"] = delivery.Event,
                ["X-InvoiceSystem-Delivery"] = delivery.PublicId.ToString(),
                ["X-InvoiceSystem-Signature"] = $"sha256={signature}"
            };
            var response = await submission.SendAsync(delivery.Webhook.Url, delivery.Load, headers, cancellationToken);
            delivery.ResponseCode = response.Code;
            delivery.Response = Trim(response.Body);
            delivery.Attempts++;
            if (response.Success)
            {
                delivery.Status = WebhookDeliveryStatus.Delivered;
                delivery.DeliveredAt = now;
                delivery.Webhook.LastDeliveryAt = now;
            }
            else
            {
                Retry(delivery, now);
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or CryptographicException)
        {
            delivery.Attempts++;
            delivery.Response = Trim(ex.Message);
            Retry(delivery, now);
            logger.LogWarning(ex, AppResponseMessages.TechnicalLogs.Message018, delivery.PublicId);
        }

        await webhookRepository.SaveChangesAsync(cancellationToken);
    }

    private static void Retry(Domain.Entities.WebhookDelivery delivery, DateTime now)
    {
        delivery.Status = delivery.Attempts >= MaxAttempts ? WebhookDeliveryStatus.Failed : WebhookDeliveryStatus.Retrying;
        delivery.NextAttemptAt = delivery.Status == WebhookDeliveryStatus.Failed ? null : now.AddMinutes(Math.Min(60, 1 << Math.Min(delivery.Attempts, 6)));
    }

    private static string Trim(string text)
    {
        if (text is null || text.Length <= 2000)
        {
            return text;
        }

        return text[..2000];
    }
}