using InvoiceSystemPE.Application.Shared;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Administra reglas de cupones para la plataforma.</summary>
public interface ICouponService
{
    /// <summary>Lista reglas promocionales configuradas.</summary>
    Task<ApiResponse<IReadOnlyList<PromoCouponDetail>>> ListAsync(CancellationToken cancellationToken = default);

    /// <summary>Crea una regla promocional sin aplicarla a ninguna orden.</summary>
    Task<ApiResponse<PromoCouponDetail>> CreateAsync(Guid operatorId, PromoCouponRequest request, CancellationToken cancellationToken = default);

    /// <summary>Desactiva una regla sin eliminarla.</summary>
    Task<ApiResponse<bool>> DeactivateAsync(Guid operatorId, Guid publicId, CancellationToken cancellationToken = default);
}