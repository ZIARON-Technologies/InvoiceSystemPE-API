using InvoiceSystemPE.Application.Shared;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Simula descuentos sin comprometer la disponibilidad del cupón.</summary>
public interface ICouponQuoteService
{
    /// <summary>Calcula el precio referencial de un primer período con cupón elegible.</summary>
    Task<ApiResponse<CouponQuote>> QueryAsync(int companyId, Guid userPublicId, CouponQuoteRequest request, CancellationToken cancellationToken = default);
}