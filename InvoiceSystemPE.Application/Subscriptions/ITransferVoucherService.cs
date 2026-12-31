using InvoiceSystemPE.Application.Shared;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Recepción de vouchers privados sin aprobación automática.</summary>
public interface ITransferVoucherService
{
    /// <summary>Valida y lee de forma limitada la carga antes de registrar el voucher.</summary>
    Task<ApiResponse<DetailVoucher>> RegisterLoadAsync(int companyId, Guid userPublicId, Guid orderId, VoucherLoad load, CancellationToken cancellationToken = default);

    /// <summary>Registra un voucher para una orden de la cuenta del propietario.</summary>
#pragma warning disable S107
    Task<ApiResponse<DetailVoucher>> RegisterAsync(int companyId, Guid userPublicId, Guid orderId, Guid destinationId, bool acceptsTerms, CheckoutTerms terms, byte[] content, CancellationToken cancellationToken = default);
#pragma warning restore S107

    /// <summary>Consulta la constancia de recepción de la orden de la cuenta.</summary>
    Task<ApiResponse<DetailVoucher>> GetAsync(int companyId, Guid userPublicId, Guid orderId, CancellationToken cancellationToken = default);
}