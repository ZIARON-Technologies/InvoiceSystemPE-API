using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Administra destinos bancarios sin eliminar registros históricos.</summary>
public sealed class TransferDestinationService(ITransferDestinationRepository transferDestinationRepository, IFinancialInstitutionRepository financialInstitutionRepository, IUserRepository userRepository, IPlatformPermissionRepository platformPermissionRepository, IAuditLog audit, TimeProvider clock) : ITransferDestinationService
{
    /// <summary>Lista destinos para un operador activo con MFA.</summary>
    public async Task<ApiResponse<IReadOnlyList<TransferDestinationDetail>>> ListAsync(Guid operatorId, CancellationToken cancellationToken = default)
    {
        var operatorName = await userRepository.GetByPublicIdAsync(operatorId, cancellationToken);
        if (operatorName is not { Active: true, MfaEnabled: true } || !(await platformPermissionRepository.ListCurrentAsync(operatorId, clock.GetUtcNow().UtcDateTime, cancellationToken)).Contains(PlatformPermissions.PaymentsConfigure, StringComparer.Ordinal))
        {
            return ApiResponse<IReadOnlyList<TransferDestinationDetail>>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden021, AppResponseCodes.Messages.BusinessErrors.Forbidden021);
        }

        var list = await transferDestinationRepository.ListAsync(true, cancellationToken);
        await audit.RegisterAsync(new AuditLog { UserId = operatorName.Id, Action = "platform.transfers.destination.list", Entity = nameof(TransferDestination), Date = clock.GetUtcNow().UtcDateTime }, cancellationToken);
        return ApiResponse<IReadOnlyList<TransferDestinationDetail>>.Ok([.. list.Select(x => Map(x))], AppResponseMessages.EndpointOperations.PlatformDestinationsTransferList, AppResponseCodes.Messages.EndpointOperations.PlatformDestinationsTransferList);
    }

    /// <summary>Registra un destino y audita al operador sin guardar el número de cuenta en la auditoría.</summary>
    public async Task<ApiResponse<TransferDestinationDetail>> CreateAsync(Guid operatorId, TransferDestinationRequest request, CancellationToken cancellationToken = default)
    {
        var entityCode = request?.EntityCode?.Trim().ToUpperInvariant();
        var entity = string.IsNullOrWhiteSpace(entityCode) ? null : await financialInstitutionRepository.GetActiveAsync(entityCode, cancellationToken);
        var data = new TransferDestinationAccount { Entity = entity?.Name, Holder = request?.Holder, Currency = request?.Currency, AccountNumber = request?.AccountNumber, Cci = request?.Cci };
        if (!TransferInformationService.Valid(data))
        {
            return ApiResponse<TransferDestinationDetail>.Invalid("destination", AppResponseMessages.BusinessErrors.Validation092, AppResponseCodes.Messages.BusinessErrors.Validation092);
        }

        var operatorName = await userRepository.GetByPublicIdAsync(operatorId, cancellationToken);
        if (operatorName is not { Active: true, MfaEnabled: true })
        {
            return ApiResponse<TransferDestinationDetail>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden021, AppResponseCodes.Messages.BusinessErrors.Forbidden021);
        }

        var destination = new TransferDestination { FinancialInstitutionId = entity.Id, Entity = data.Entity.Trim(), Holder = data.Holder.Trim(), Currency = data.Currency.Trim().ToUpperInvariant(), AccountNumber = data.AccountNumber.Trim(), Cci = string.IsNullOrWhiteSpace(data.Cci) ? null : data.Cci.Trim() };
        var auditRecord = new AuditLog { UserId = operatorName.Id, Action = "platform.transfers.destination.create", Entity = nameof(TransferDestination), EntityId = destination.PublicId.ToString(), Date = clock.GetUtcNow().UtcDateTime };
        if (!await transferDestinationRepository.CreateAsync(destination, auditRecord, cancellationToken))
        {
            return ApiResponse<TransferDestinationDetail>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden025, AppResponseCodes.Messages.BusinessErrors.Forbidden025);
        }

        return ApiResponse<TransferDestinationDetail>.Ok(Map(destination, entity.Code), AppResponseMessages.EndpointOperations.PlatformDestinationsTransferCreate, AppResponseCodes.Messages.EndpointOperations.PlatformDestinationsTransferCreate);
    }

    /// <summary>Desactiva un destino sin borrar el registro ni sus auditorías.</summary>
    public async Task<ApiResponse<bool>> DeactivateAsync(Guid operatorId, Guid destinationId, CancellationToken cancellationToken = default)
    {
        if (destinationId == Guid.Empty)
        {
            return ApiResponse<bool>.Invalid("destination", AppResponseMessages.BusinessErrors.Validation093, AppResponseCodes.Messages.BusinessErrors.Validation093);
        }

        var operatorName = await userRepository.GetByPublicIdAsync(operatorId, cancellationToken);
        if (operatorName is not { Active: true, MfaEnabled: true })
        {
            return ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden021, AppResponseCodes.Messages.BusinessErrors.Forbidden021);
        }

        var auditRecord = new AuditLog { UserId = operatorName.Id, Action = "platform.transfers.destination.deactivate", Entity = nameof(TransferDestination), EntityId = destinationId.ToString(), Date = clock.GetUtcNow().UtcDateTime };
        return await transferDestinationRepository.DeactivateAsync(destinationId, auditRecord, cancellationToken)
            ? ApiResponse<bool>.Ok(true, AppResponseMessages.EndpointOperations.PlatformDestinationsTransferDeactivate, AppResponseCodes.Messages.EndpointOperations.PlatformDestinationsTransferDeactivate)
            : ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict099, AppResponseCodes.Messages.BusinessErrors.Conflict099);
    }

    private static TransferDestinationDetail Map(TransferDestination destination, string entityCode = null)
    {
        return new TransferDestinationDetail(destination.PublicId, destination.FinancialInstitution?.Code ?? entityCode, destination.Entity, destination.Holder, destination.Currency, destination.AccountNumber, destination.Cci, destination.Active);
    }
}