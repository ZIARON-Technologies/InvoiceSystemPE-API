using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Consulta administrativa auditada de solicitudes comerciales.</summary>
public sealed class PlatformCustomPlanRequestService(ICustomPlanRequestRepository customPlanRequestRepository, IUserRepository userRepository, IAuditLog audit, TimeProvider clock) : IPlatformCustomPlanRequestService
{
    /// <summary>Cierra una solicitud sin propuestas aceptadas y conserva el motivo para el titular.</summary>
    public async Task<ApiResponse<bool>> CloseAsync(Guid operatorId, Guid requestId, string reason, CancellationToken cancellationToken = default)
    {
        reason = reason?.Trim();
        if (requestId == Guid.Empty || string.IsNullOrWhiteSpace(reason) || reason.Length > 500)
        {
            return ApiResponse<bool>.Invalid("reason", AppResponseMessages.BusinessErrors.Validation123, AppResponseCodes.Messages.BusinessErrors.Validation123);
        }

        var operatorName = await userRepository.GetByPublicIdAsync(operatorId, cancellationToken);
        if (operatorName is not { Active: true, MfaEnabled: true })
        {
            return ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden021, AppResponseCodes.Messages.BusinessErrors.Forbidden021);
        }

        return await customPlanRequestRepository.CloseAsync(requestId, operatorId, reason, clock.GetUtcNow().UtcDateTime, cancellationToken)
            ? ApiResponse<bool>.Ok(true, AppResponseMessages.EndpointOperations.PlatformRequestsCustomPlanClose, AppResponseCodes.Messages.EndpointOperations.PlatformRequestsCustomPlanClose)
            : ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict159, AppResponseCodes.Messages.BusinessErrors.Conflict159);
    }

    /// <summary>Lista solicitudes para un operador activo con MFA.</summary>
    public async Task<ApiResponse<IReadOnlyList<PlatformCustomPlanRequest>>> ListAsync(Guid operatorId, long beforeOf, int limit, CancellationToken cancellationToken = default)
    {
        if (beforeOf < 0 || limit is < 1 or > 100)
        {
            return ApiResponse<IReadOnlyList<PlatformCustomPlanRequest>>.Invalid("paginacion", AppResponseMessages.BusinessErrors.Validation124, AppResponseCodes.Messages.BusinessErrors.Validation124);
        }

        var operatorName = await userRepository.GetByPublicIdAsync(operatorId, cancellationToken);
        if (operatorName is not { Active: true, MfaEnabled: true })
        {
            return ApiResponse<IReadOnlyList<PlatformCustomPlanRequest>>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden021, AppResponseCodes.Messages.BusinessErrors.Forbidden021);
        }

        var list = await customPlanRequestRepository.ListPlatformAsync(beforeOf, limit, cancellationToken);
        await audit.RegisterAsync(new AuditLog { UserId = operatorName.Id, Action = "platform.custom-plans.list", Entity = nameof(CustomPlanRequest), Date = clock.GetUtcNow().UtcDateTime }, cancellationToken);
        var now = clock.GetUtcNow().UtcDateTime;
        return ApiResponse<IReadOnlyList<PlatformCustomPlanRequest>>.Ok([.. list.Select(x =>
        {
            var current = x.Proposals.SingleOrDefault();
            var status = (x.WithdrawnAt, x.ClosedAt, current) switch
            {
                (not null, _, _) => "withdrawn",
                (_, not null, _) => "cerrada",
                (_, _, null) => "pending",
                (_, _, { AcceptedAt: not null }) => "accepted",
                (_, _, var proposal) when proposal.ExpiresAt <= now => "expired",
                _ => "proposal"
            };
            return new PlatformCustomPlanRequest(x.Account.PublicId, x.Account.Name, new CustomPlanRequestDetail(x.PublicId, x.Id, x.Companies, x.Users, x.MonthlyDocuments, x.RequiresApi, x.Detail, x.RequestedAt, x.WithdrawnAt, x.ClosedAt, x.ClosingReason), current is null ? null : CustomProposalService.Map(current), status);
        })], AppResponseMessages.EndpointOperations.PlatformRequestsCustomPlanList, AppResponseCodes.Messages.EndpointOperations.PlatformRequestsCustomPlanList);
    }
}