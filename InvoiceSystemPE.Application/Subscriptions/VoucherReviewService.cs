using InvoiceSystemPE.Application.Documents;
using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using System.Security.Cryptography;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Consulta la cola de revisión y audita las descargas de evidencia.</summary>
public sealed class VoucherReviewService(ITransferVoucherRepository transferVoucherRepository, IUserRepository userRepository, IFileStorage storage, IAuditLog audit, IFinancialInstitutionRepository financialInstitutionRepository, TimeProvider clock) : IVoucherReviewService
{
    /// <summary>Lista revisiones resueltas y audita la consulta.</summary>
    public async Task<ApiResponse<Page<ResolvedVoucherDetail>>> ListResolvedAsync(Guid operatorId, Guid? accountId, bool? approved, int pageNumber, int size, CancellationToken cancellationToken = default)
    {
        if (accountId == Guid.Empty || pageNumber < 1 || size is < 1 or > 100 || (long)(pageNumber - 1) * size > int.MaxValue)
        {
            return ApiResponse<Page<ResolvedVoucherDetail>>.Invalid("filters", AppResponseMessages.BusinessErrors.Validation102, AppResponseCodes.Messages.BusinessErrors.Validation102);
        }

        var operatorName = await userRepository.GetByPublicIdAsync(operatorId, cancellationToken);
        if (operatorName is not { Active: true, MfaEnabled: true })
        {
            return ApiResponse<Page<ResolvedVoucherDetail>>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden021, AppResponseCodes.Messages.BusinessErrors.Forbidden021);
        }

        var (records, total) = await transferVoucherRepository.ListResolvedAsync(accountId, approved, pageNumber, size, cancellationToken);
        await audit.RegisterAsync(new AuditLog { UserId = operatorName.Id, Action = "platform.vouchers.resolvedItems.list", Entity = nameof(TransferVoucher), EntityId = accountId?.ToString(), Date = clock.GetUtcNow().UtcDateTime }, cancellationToken);
        var items = records.Select(x => new ResolvedVoucherDetail(x.PublicId, x.Account.PublicId, x.Account.Name, x.Order.PublicId, x.Order.PlanName, x.Order.Cycle, x.Order.Amount, x.CreatedAt, x.Approved.Value, x.ResolvedAt, x.ResolvedBy, x.ResolutionReason, MapDestination(x.TransferDestination))).ToList();

        return ApiResponse<Page<ResolvedVoucherDetail>>.Ok(new Page<ResolvedVoucherDetail>(items, total, pageNumber, size), AppResponseMessages.EndpointOperations.PlatformVouchersListResolved, AppResponseCodes.Messages.EndpointOperations.PlatformVouchersListResolved);
    }

    /// <summary>Resuelve un voucher y activa el primer plan pagado solo si se confirma la transferencia.</summary>
#pragma warning disable S3776
    public async Task<ApiResponse<bool>> ResolveAsync(Guid operatorId, Guid voucherId, VoucherResolutionRequest request, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        var reason = request?.Reason?.Trim();
        if (request is null || string.IsNullOrWhiteSpace(reason) || reason.Length > 500)
        {
            return ApiResponse<bool>.Invalid("reason", AppResponseMessages.BusinessErrors.Validation119, AppResponseCodes.Messages.BusinessErrors.Validation119);
        }

        var operatorName = await userRepository.GetByPublicIdAsync(operatorId, cancellationToken);
        if (operatorName is not { Active: true, MfaEnabled: true })
        {
            return ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden044, AppResponseCodes.Messages.BusinessErrors.Forbidden044);
        }

        var voucher = await transferVoucherRepository.GetPendingAsync(voucherId, cancellationToken);
        if (voucher is null)
        {
            return ApiResponse<bool>.NotFound(AppResponseMessages.BusinessErrors.NotFound036, AppResponseCodes.Messages.BusinessErrors.NotFound036);
        }

        if (voucher.SentBy == operatorId)
        {
            return ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden045, AppResponseCodes.Messages.BusinessErrors.Forbidden045);
        }

        string referenceHash = null;
        int? financialInstitutionId = null;
        if (request.Approve)
        {
            var entity = request.BankEntity?.Trim().ToUpperInvariant();
            var reference = request.BankReference?.Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(entity) || entity.Length > 50 || string.IsNullOrEmpty(reference) || reference.Length > 100 || request.ConfirmedAmount is null or <= 0
                || entity.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-') || reference.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-'))
            {
                return ApiResponse<bool>.Invalid("bankReference", AppResponseMessages.BusinessErrors.Validation120, AppResponseCodes.Messages.BusinessErrors.Validation120);
            }

            var registeredEntity = await financialInstitutionRepository.GetByCodeAsync(entity, cancellationToken);
            if (registeredEntity is null)
            {
                return ApiResponse<bool>.Invalid("bankEntity", AppResponseMessages.BusinessErrors.Validation121, AppResponseCodes.Messages.BusinessErrors.Validation121);
            }
            if (voucher.TransferDestination?.FinancialInstitutionId != registeredEntity.Id)
            {
                return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict150, AppResponseCodes.Messages.BusinessErrors.Conflict150);
            }
            financialInstitutionId = registeredEntity.Id;

            var content = await storage.ReadAsync(voucher.Path, cancellationToken);
            if (content is null || content.LongLength != voucher.Size || !string.Equals(Convert.ToHexString(SHA256.HashData(content)), voucher.HashSha256, StringComparison.Ordinal))
            {
                return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict151, AppResponseCodes.Messages.BusinessErrors.Conflict151);
            }

            referenceHash = Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes($"{registeredEntity.PublicId:N}:{reference}")));
        }

        var result = await transferVoucherRepository.ResolveAsync(voucherId, operatorId, request.Approve, reason, financialInstitutionId, referenceHash, request.ConfirmedAmount, clock.GetUtcNow().UtcDateTime, cancellationToken);
        return result switch
        {
            VoucherResolutionResult.Resolved => ApiResponse<bool>.Ok(true, AppResponseMessages.EndpointOperations.PlatformVouchersResolve, AppResponseCodes.Messages.EndpointOperations.PlatformVouchersResolve),
            VoucherResolutionResult.NotFound => ApiResponse<bool>.NotFound(AppResponseMessages.BusinessErrors.NotFound037, AppResponseCodes.Messages.BusinessErrors.NotFound037),
            _ => ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict152, AppResponseCodes.Messages.BusinessErrors.Conflict152)
        };
    }

    /// <summary>Lista vouchers pendientes y registra quién accedió.</summary>
    public async Task<ApiResponse<Page<VoucherReview>>> ListAsync(Guid operatorId, int pageNumber, int size, CancellationToken cancellationToken = default)
    {
        if (pageNumber < 1 || size is < 1 or > 100 || (long)(pageNumber - 1) * size > int.MaxValue)
        {
            return ApiResponse<Page<VoucherReview>>.Invalid("pagination", AppResponseMessages.BusinessErrors.Validation100, AppResponseCodes.Messages.BusinessErrors.Validation100);
        }

        var operatorName = await userRepository.GetByPublicIdAsync(operatorId, cancellationToken);
        if (operatorName is not { Active: true, MfaEnabled: true })
        {
            return ApiResponse<Page<VoucherReview>>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden021, AppResponseCodes.Messages.BusinessErrors.Forbidden021);
        }

        var (records, total) = await transferVoucherRepository.ListPendingAsync(pageNumber, size, cancellationToken);
        await audit.RegisterAsync(new AuditLog { UserId = operatorName.Id, Action = "platform.vouchers.list", Entity = nameof(TransferVoucher), Date = clock.GetUtcNow().UtcDateTime }, cancellationToken);
        var items = records.Select(x => new VoucherReview(x.PublicId, x.Account.PublicId, x.Account.Name, x.Order.PublicId, x.Order.PlanName, x.Order.Cycle, x.Order.Amount, x.CreatedAt, MapDestination(x.TransferDestination))).ToList();

        return ApiResponse<Page<VoucherReview>>.Ok(new Page<VoucherReview>(items, total, pageNumber, size), AppResponseMessages.EndpointOperations.PlatformVouchersList, AppResponseCodes.Messages.EndpointOperations.PlatformVouchersList);
    }

    /// <summary>Descarga un voucher pendiente verificando su huella y auditando el acceso.</summary>
    public async Task<ApiResponse<DownloadFile>> DownloadAsync(Guid operatorId, Guid voucherId, CancellationToken cancellationToken = default)
    {
        var operatorName = await userRepository.GetByPublicIdAsync(operatorId, cancellationToken);
        if (operatorName is not { Active: true, MfaEnabled: true })
        {
            return ApiResponse<DownloadFile>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden021, AppResponseCodes.Messages.BusinessErrors.Forbidden021);
        }

        var voucher = await transferVoucherRepository.GetPendingAsync(voucherId, cancellationToken);
        if (voucher is null)
        {
            return ApiResponse<DownloadFile>.NotFound(AppResponseMessages.BusinessErrors.NotFound036, AppResponseCodes.Messages.BusinessErrors.NotFound036);
        }

        var content = await storage.ReadAsync(voucher.Path, cancellationToken);
        if (content is null || content.LongLength != voucher.Size || !string.Equals(Convert.ToHexString(SHA256.HashData(content)), voucher.HashSha256, StringComparison.Ordinal))
        {
            return ApiResponse<DownloadFile>.Conflict(AppResponseMessages.BusinessErrors.Conflict151, AppResponseCodes.Messages.BusinessErrors.Conflict151);
        }

        await audit.RegisterAsync(new AuditLog { AccountId = voucher.AccountId, UserId = operatorName.Id, Action = "platform.vouchers.download", Entity = nameof(TransferVoucher), EntityId = voucher.PublicId.ToString(), Date = clock.GetUtcNow().UtcDateTime }, cancellationToken);

        return ApiResponse<DownloadFile>.Ok(new DownloadFile($"voucher-{voucher.PublicId:N}.bin", "application/octet-stream", content));
    }

    private static TransferDestinationDetail MapDestination(TransferDestination destination)
    {
        return destination is null ? null : new TransferDestinationDetail(destination.PublicId, destination.FinancialInstitution?.Code, destination.Entity, destination.Holder, destination.Currency, destination.AccountNumber, destination.Cci, destination.Active);
    }
}