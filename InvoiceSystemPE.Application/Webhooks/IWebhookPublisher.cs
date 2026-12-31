namespace InvoiceSystemPE.Application.Webhooks;

/// <summary>Encola eventos internos para integradores sin exponer entidades de dominio.</summary>
public interface IWebhookPublisher
{
    /// <summary>Registra una entrega por cada webhook de la empresa suscrito al cambio de estado del comprobante.</summary>
    /// <param name="companyId">Identificador interno de la empresa.</param>
    /// <param name="publicIdDocument">Identificador público del comprobante.</param>
    /// <param name="status">Estado nuevo.</param>
    /// <param name="sunatCode">Código de respuesta de SUNAT, si lo hay.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Una tarea que termina al registrar las entregas.</returns>
    Task PublishDocumentStatusAsync(int companyId, Guid publicIdDocument, string status, string sunatCode, CancellationToken cancellationToken = default);
}