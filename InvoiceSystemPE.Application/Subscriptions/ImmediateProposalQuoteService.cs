using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Simula el precio de una mejora personalizada inmediata sin crear una orden.</summary>
public sealed class ImmediateProposalQuoteService(ICompanyRepository companyRepository, ISecurityRepository securityRepository, ISubscriptionRepository subscriptionRepository, ICustomPlanRequestRepository customPlanRequestRepository, TimeProvider clock) : IImmediateProposalQuoteService
{
    /// <summary>Calcula el crédito proporcional y el costo de la propuesta aceptada.</summary>
    public async Task<ApiResponse<ImmediateProposalQuote>> QueryAsync(int companyId, Guid userId, Guid requestId, CancellationToken cancellationToken = default)
    {
        if (requestId == Guid.Empty)
        {
            return ApiResponse<ImmediateProposalQuote>.Invalid("request", AppResponseMessages.BusinessErrors.Validation088, AppResponseCodes.Messages.BusinessErrors.Validation088);
        }

        if (!await companyRepository.IsOwnerAsync(companyId, userId, cancellationToken))
        {
            return ApiResponse<ImmediateProposalQuote>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden024, AppResponseCodes.Messages.BusinessErrors.Forbidden024);
        }

        var account = await securityRepository.CompanyAccountAsync(companyId, cancellationToken);
        var proposal = account is null ? null : await customPlanRequestRepository.GetProposalAsync(account.Value, requestId, cancellationToken);
        var current = account is null ? null : await subscriptionRepository.CurrentAsync(account.Value, cancellationToken);
        var period = current?.SubscriptionPeriod;
        var now = clock.GetUtcNow().UtcDateTime;
        if (proposal is null || proposal.AcceptedBy != userId || proposal.AcceptedAt is null || proposal.AcceptedAt > now || proposal.ExpiresAt <= now || proposal.ReplacedAt is not null || proposal.Request.WithdrawnAt is not null
            || current?.Status != SubscriptionStatus.Active || period is null || period.BlockedByPayment || period.Start > now || period.End <= now || period.End <= period.Start
            || current.StartDate != period.Start || current.EndDate != period.End)
        {
            return ApiResponse<ImmediateProposalQuote>.Conflict(AppResponseMessages.BusinessErrors.Conflict094, AppResponseCodes.Messages.BusinessErrors.Conflict094);
        }

        if (await subscriptionRepository.ObservedCreditAsync(account.Value, period.Id, cancellationToken))
        {
            return ApiResponse<ImmediateProposalQuote>.Conflict(AppResponseMessages.BusinessErrors.Conflict089, AppResponseCodes.Messages.BusinessErrors.Conflict089);
        }

        var calculation = CustomImprovementCalculation.Calculate(period, proposal, now);
        if (calculation is null)
        {
            return ApiResponse<ImmediateProposalQuote>.Conflict(AppResponseMessages.BusinessErrors.Conflict095, AppResponseCodes.Messages.BusinessErrors.Conflict095);
        }

        var (credit, cost) = calculation.Value;
        return ApiResponse<ImmediateProposalQuote>.Ok(new ImmediateProposalQuote(proposal.PublicId, now, period.End, proposal.Price, credit, cost, cost - credit), AppResponseMessages.EndpointOperations.RequestsCustomPlanQuoteImmediate, AppResponseCodes.Messages.EndpointOperations.RequestsCustomPlanQuoteImmediate);
    }

}