using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using System.Security.Cryptography;

namespace InvoiceSystemPE.Application.Webhooks;

/// <summary>Administra los destinos de eventos de integraciones de una empresa.</summary>
public sealed class WebhooksService(IWebhookRepository webhookRepository, ISensitiveDataProtector protector, IAuditLog audit) : IWebhooksService
{
    /// <summary>Eventos disponibles; la UI los lista desde <c>GET api/webhooks/eventos</c>.</summary>
    private static readonly IReadOnlyList<WebhookEvent> Available =
    [
        new("document.changed-status", AppResponseMessages.Webhook.DocumentStatusChanged),
        new("despatch-advice.changed-status", AppResponseMessages.Webhook.GuideStatusChanged)
    ];

    private static readonly HashSet<string> AllowedEvents = new(Available.Select(x => x.Code), StringComparer.Ordinal);

    /// <summary>Cantidad de entregas que muestra el historial.</summary>
    private const int RecentDeliveries = 20;

    /// <summary>Eventos que se pueden elegir al registrar un webhook.</summary>
    public ApiResponse<IReadOnlyList<WebhookEvent>> Events() => ApiResponse<IReadOnlyList<WebhookEvent>>.Ok(Available, AppResponseMessages.Operations.WebhookEventsListed, AppResponseCodes.Messages.Operations.WebhookEventsListed);

    /// <summary>Últimas entregas de un webhook (historial con su estado y la respuesta HTTP).</summary>
    public async Task<ApiResponse<IReadOnlyList<WebhookDeliveryItem>>> DeliveriesAsync(Guid publicId, CancellationToken cancellationToken = default)
    {
        var webhook = await webhookRepository.GetAsync(publicId, cancellationToken);
        if (webhook is null)
        {
            return ApiResponse<IReadOnlyList<WebhookDeliveryItem>>.NotFound(AppResponseMessages.Webhook.NotFound, AppResponseCodes.Messages.Webhook.NotFound);
        }

        var deliveries = await webhookRepository.RecentAsync(webhook.Id, RecentDeliveries, cancellationToken);

        return ApiResponse<IReadOnlyList<WebhookDeliveryItem>>.Ok([.. deliveries.Select(x => new WebhookDeliveryItem(x.PublicId, x.Event, x.EventId, x.Status, x.Attempts, x.ResponseCode, x.DeliveredAt, x.NextAttemptAt))], AppResponseMessages.Operations.WebhookDeliveriesListed, AppResponseCodes.Messages.Operations.WebhookDeliveriesListed);
    }

    /// <summary>Webhooks de la empresa activa.</summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Los webhooks.</returns>
    public async Task<ApiResponse<IReadOnlyList<DetailWebhook>>> ListAsync(CancellationToken cancellationToken = default)
    {
        var items = await webhookRepository.ListAsync(cancellationToken);

        return ApiResponse<IReadOnlyList<DetailWebhook>>.Ok([.. items.Select(x => Map(x))], AppResponseMessages.Operations.WebhooksListed, AppResponseCodes.Messages.Operations.WebhooksListed);
    }

    /// <summary>Crea un webhook y devuelve su secreto una sola vez.</summary>
    /// <param name="companyId">Identificador interno de la empresa.</param>
    /// <param name="data">URL y eventos.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El webhook creado con su secreto.</returns>
    public async Task<ApiResponse<DetailWebhook>> CreateAsync(int companyId, WebhookData data, CancellationToken cancellationToken = default)
    {
        var validation = Validate(data);
        if (!validation.Status)
        {
            return ApiResponse<DetailWebhook>.Invalid(validation.FieldErrors, validation.MessageCode, validation.MessageCodes);
        }

        var secret = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        var webhook = new Webhook
        {
            CompanyId = companyId,
            Url = validation.Value.Url,
            Events = string.Join(',', validation.Value.Events),
            Active = validation.Value.Active,
            ProtectedSecret = protector.Protect(secret)
        };
        webhookRepository.Add(webhook);
        await webhookRepository.SaveChangesAsync(cancellationToken);
        // La URL puede llevar credenciales del cliente en la consulta: se audita solo el servidor.
        await audit.RegisterOperationAsync(AuditActions.CreatedWebhook, companyId, nameof(Webhook), webhook.PublicId.ToString(), new { Server = Server(webhook.Url), webhook.Events, webhook.Active }, cancellationToken);

        return ApiResponse<DetailWebhook>.Ok(Map(webhook, secret), AppResponseMessages.Operations.WebhookCreated, AppResponseCodes.Messages.Operations.WebhookCreated);
    }

    /// <summary>Cambia la URL, los eventos o el estado de un webhook.</summary>
    /// <param name="publicId">Identificador público del webhook.</param>
    /// <param name="data">URL y eventos.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El webhook actualizado.</returns>
    public async Task<ApiResponse<DetailWebhook>> UpdateAsync(Guid publicId, WebhookData data, CancellationToken cancellationToken = default)
    {
        var webhook = await webhookRepository.GetAsync(publicId, cancellationToken);
        if (webhook is null)
        {
            return ApiResponse<DetailWebhook>.NotFound(AppResponseMessages.Webhook.NotFound, AppResponseCodes.Messages.Webhook.NotFound);
        }

        var validation = Validate(data);
        if (!validation.Status)
        {
            return ApiResponse<DetailWebhook>.Invalid(validation.FieldErrors, validation.MessageCode, validation.MessageCodes);
        }

        webhook.Url = validation.Value.Url;
        webhook.Events = string.Join(',', validation.Value.Events);
        webhook.Active = validation.Value.Active;
        await webhookRepository.SaveChangesAsync(cancellationToken);
        await audit.RegisterOperationAsync(AuditActions.UpdatedWebhook, webhook.CompanyId, nameof(Webhook), webhook.PublicId.ToString(), new { Server = Server(webhook.Url), webhook.Events, webhook.Active }, cancellationToken);

        return ApiResponse<DetailWebhook>.Ok(Map(webhook), AppResponseMessages.Operations.WebhookUpdated, AppResponseCodes.Messages.Operations.WebhookUpdated);
    }

    /// <summary>Genera un secreto nuevo y lo devuelve una sola vez.</summary>
    /// <param name="publicId">Identificador público del webhook.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El webhook con su secreto nuevo.</returns>
    public async Task<ApiResponse<DetailWebhook>> RegenerateSecretAsync(Guid publicId, CancellationToken cancellationToken = default)
    {
        var webhook = await webhookRepository.GetAsync(publicId, cancellationToken);
        if (webhook is null)
        {
            return ApiResponse<DetailWebhook>.NotFound(AppResponseMessages.Webhook.NotFound, AppResponseCodes.Messages.Webhook.NotFound);
        }

        var secret = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        webhook.ProtectedSecret = protector.Protect(secret);
        await webhookRepository.SaveChangesAsync(cancellationToken);
        await audit.RegisterOperationAsync(AuditActions.RegeneratedSecretWebhook, webhook.CompanyId, nameof(Webhook), webhook.PublicId.ToString(), null, cancellationToken);

        return ApiResponse<DetailWebhook>.Ok(Map(webhook, secret), AppResponseMessages.Operations.WebhookSecretRegenerated, AppResponseCodes.Messages.Operations.WebhookSecretRegenerated);
    }

    /// <summary>Elimina un webhook con sus entregas.</summary>
    /// <param name="publicId">Identificador público del webhook.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns><c>true</c> si se eliminó.</returns>
    public async Task<ApiResponse<bool>> DeleteAsync(Guid publicId, CancellationToken cancellationToken = default)
    {
        var webhook = await webhookRepository.GetAsync(publicId, cancellationToken);
        if (webhook is null)
        {
            return ApiResponse<bool>.NotFound(AppResponseMessages.Webhook.NotFound, AppResponseCodes.Messages.Webhook.NotFound);
        }

        webhookRepository.Delete(webhook);
        await webhookRepository.SaveChangesAsync(cancellationToken);
        await audit.RegisterOperationAsync(AuditActions.DeletedWebhook, webhook.CompanyId, nameof(Webhook), webhook.PublicId.ToString(), new { Server = Server(webhook.Url) }, cancellationToken);

        return ApiResponse<bool>.Ok(true);
    }

    private static ApiResponse<WebhookData> Validate(WebhookData data)
    {
        if (data is null || !Uri.TryCreate(data.Url?.Trim(), UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps || !string.IsNullOrEmpty(uri.UserInfo) || !NetworkAddresses.IsPublicHost(uri.Host))
        {
            return ApiResponse<WebhookData>.Invalid("url", AppResponseMessages.Webhook.InvalidUrl, AppResponseCodes.Messages.Webhook.InvalidUrl);
        }

        var events = (data.Events ?? []).Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).Distinct(StringComparer.Ordinal).ToList();
        if (events.Count == 0 || events.Any(x => !AllowedEvents.Contains(x)))
        {
            return ApiResponse<WebhookData>.Invalid("events", AppResponseMessages.Webhook.InvalidEvents, AppResponseCodes.Messages.Webhook.InvalidEvents);
        }

        return ApiResponse<WebhookData>.Ok(new WebhookData(uri.AbsoluteUri, events, data.Active));
    }

    private static DetailWebhook Map(Webhook webhook, string secret = null)
    {
        return new DetailWebhook(webhook.PublicId, webhook.Url, webhook.Events.Split(',', StringSplitOptions.RemoveEmptyEntries), webhook.Active, webhook.LastDeliveryAt, secret);
    }

    /// <summary>
    /// Servidor de la URL (sin ruta ni consulta), para auditar sin copiar posibles credenciales del cliente.
    /// </summary>
    /// <param name="url">URL del webhook.</param>
    /// <returns>El servidor, o null si la URL no es válida.</returns>
    private static string Server(string url)
    {
        return Uri.TryCreate(url, UriKind.Absolute, out var uri) ? uri.Host : null;
    }
}