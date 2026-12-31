using InvoiceSystemPE.Application.Documents;
using InvoiceSystemPE.Application.Shared;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Consulta operativa de vouchers; la autorización de plataforma se exige en el punto de entrada.</summary>
public interface IVoucherReviewService
{
    /// <summary>Lista revisiones resueltas y audita la consulta.</summary>
    Task<ApiResponse<Page<ResolvedVoucherDetail>>> ListResolvedAsync(Guid operatorId, Guid? accountId, bool? approved, int pageNumber, int size, CancellationToken cancellationToken = default);

    /// <summary>Lista vouchers pendientes y registra quién accedió.</summary>
    Task<ApiResponse<Page<VoucherReview>>> ListAsync(Guid operatorId, int pageNumber, int size, CancellationToken cancellationToken = default);

    /// <summary>Descarga un voucher pendiente verificando su huella y auditando el acceso.</summary>
    Task<ApiResponse<DownloadFile>> DownloadAsync(Guid operatorId, Guid voucherId, CancellationToken cancellationToken = default);

    /// <summary>Resuelve un voucher y activa el primer plan pagado solo si se confirma la transferencia.</summary>
    Task<ApiResponse<bool>> ResolveAsync(Guid operatorId, Guid voucherId, VoucherResolutionRequest request, CancellationToken cancellationToken = default);
}