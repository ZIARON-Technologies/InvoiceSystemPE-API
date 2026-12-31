using InvoiceSystemPE.Application.Shared;

namespace InvoiceSystemPE.Application.Webhooks;

/// <summary>Administra los destinos de eventos de integraciones de una empresa.</summary>
public interface IWebhooksService
{
    /// <summary>Eventos que se pueden elegir al registrar un webhook.</summary>
    ApiResponse<IReadOnlyList<WebhookEvent>> Events();

    /// <summary>Últimas entregas de un webhook (historial con su estado y la respuesta HTTP).</summary>
    Task<ApiResponse<IReadOnlyList<WebhookDeliveryItem>>> DeliveriesAsync(Guid publicId, CancellationToken cancellationToken = default);

    /// <summary>Webhooks de la empresa activa.</summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Los webhooks.</returns>
    Task<ApiResponse<IReadOnlyList<DetailWebhook>>> ListAsync(CancellationToken cancellationToken = default);
    /// <summary>Crea un webhook y devuelve su secreto una sola vez.</summary>
    /// <param name="companyId">Identificador interno de la empresa.</param>
    /// <param name="data">URL y eventos.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El webhook creado con su secreto.</returns>
    Task<ApiResponse<DetailWebhook>> CreateAsync(int companyId, WebhookData data, CancellationToken cancellationToken = default);
    /// <summary>Cambia la URL, los eventos o el estado de un webhook.</summary>
    /// <param name="publicId">Identificador público del webhook.</param>
    /// <param name="data">URL y eventos.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El webhook actualizado.</returns>
    Task<ApiResponse<DetailWebhook>> UpdateAsync(Guid publicId, WebhookData data, CancellationToken cancellationToken = default);
    /// <summary>Genera un secreto nuevo y lo devuelve una sola vez.</summary>
    /// <param name="publicId">Identificador público del webhook.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El webhook con su secreto nuevo.</returns>
    Task<ApiResponse<DetailWebhook>> RegenerateSecretAsync(Guid publicId, CancellationToken cancellationToken = default);
    /// <summary>Elimina un webhook con sus entregas.</summary>
    /// <param name="publicId">Identificador público del webhook.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns><c>true</c> si se eliminó.</returns>
    Task<ApiResponse<bool>> DeleteAsync(Guid publicId, CancellationToken cancellationToken = default);
}