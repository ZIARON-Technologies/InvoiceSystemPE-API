using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Registro privado de vouchers de transferencia por cuenta.</summary>
public interface ITransferVoucherRepository
{
    /// <summary>Obtiene el identificador de un destino, incluso si ya no admite pagos nuevos.</summary>
    Task<int?> GetDestinationAsync(Guid destinationId, CancellationToken cancellationToken = default);

    /// <summary>Registra un voucher privado si no hay otro pago pendiente en la cuenta.</summary>
    Task<TransferVoucher> RegisterAsync(TransferVoucher voucher, byte[] content, CancellationToken cancellationToken = default);

    /// <summary>Busca el voucher de una orden dentro de su cuenta titular.</summary>
    Task<TransferVoucher> GetAsync(int accountId, long orderId, CancellationToken cancellationToken = default);

    /// <summary>Lista revisiones resueltas con filtros opcionales, sin cargar el archivo.</summary>
    Task<(IReadOnlyList<TransferVoucher> Items, int Total)> ListResolvedAsync(Guid? accountId, bool? approved, int pageNumber, int size, CancellationToken cancellationToken = default);

    /// <summary>Lista vouchers pendientes para la revisión operativa de plataforma.</summary>
    Task<(IReadOnlyList<TransferVoucher> Items, int Total)> ListPendingAsync(int pageNumber, int size, CancellationToken cancellationToken = default);

    /// <summary>Obtiene un voucher pendiente por su identificador público para revisión.</summary>
    Task<TransferVoucher> GetPendingAsync(Guid publicId, CancellationToken cancellationToken = default);

    /// <summary>Resuelve una revisión y aplica la suscripción en la misma transacción cuando se aprueba.</summary>
#pragma warning disable S107
    Task<VoucherResolutionResult> ResolveAsync(Guid publicId, Guid operatorId, bool approve, string reason, int? financialInstitutionId, string referenceHash, decimal? confirmedAmount, DateTime nowUtc, CancellationToken cancellationToken = default);
#pragma warning restore S107
}