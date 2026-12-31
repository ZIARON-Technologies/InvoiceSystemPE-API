using InvoiceSystemPE.Domain.Interfaces;
using System.Text.Json;

namespace InvoiceSystemPE.Application.Webhooks;

/// <summary>Encola eventos internos para integradores sin exponer entidades de dominio.</summary>
public sealed class WebhookPublisher(IWebhookRepository webhookRepository) : IWebhookPublisher
{
    /// <summary>
    /// Opciones JSON de la web (camelCase), creadas una sola vez.
    /// </summary>
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private const string DocumentStatusEvent = "document.changed-status";

    /// <summary>Registra una entrega por cada webhook de la empresa suscrito al cambio de estado del comprobante.</summary>
    /// <param name="companyId">Identificador interno de la empresa.</param>
    /// <param name="publicIdDocument">Identificador público del comprobante.</param>
    /// <param name="status">Estado nuevo.</param>
    /// <param name="sunatCode">Código de respuesta de SUNAT, si lo hay.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Una tarea que termina al registrar las entregas.</returns>
    public async Task PublishDocumentStatusAsync(int companyId, Guid publicIdDocument, string status, string sunatCode, CancellationToken cancellationToken = default)
    {
        var destinations = await webhookRepository.ActiveForEventAsync(companyId, DocumentStatusEvent, cancellationToken);
        if (destinations.Count == 0)
        {
            return;
        }

        var eventId = $"document:{publicIdDocument}:{status}:{sunatCode}";
        var load = JsonSerializer.Serialize(new { id = publicIdDocument, status, sunatCode }, JsonOptions);
        foreach (var destination in destinations)
        {
            webhookRepository.AddDelivery(new Domain.Entities.WebhookDelivery
            {
                CompanyId = companyId,
                WebhookId = destination.Id,
                Event = DocumentStatusEvent,
                EventId = eventId,
                Load = load
            });
        }

        await webhookRepository.SaveChangesAsync(cancellationToken);
    }
}