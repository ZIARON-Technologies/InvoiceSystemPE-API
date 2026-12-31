using InvoiceSystemPE.Application.Shared;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Calcula la renovación autorizada de forma informativa sin reservar ni cobrar.</summary>
public interface IRenewalProjectionService
{
    /// <summary>Proyecta el siguiente período y contrasta el importe con el límite aceptado.</summary>
    Task<ApiResponse<RenewalProjection>> QueryAsync(int companyId, Guid userId, CancellationToken cancellationToken = default);
}