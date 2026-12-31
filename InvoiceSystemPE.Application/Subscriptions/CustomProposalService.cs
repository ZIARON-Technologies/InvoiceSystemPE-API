using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using System.Diagnostics.CodeAnalysis;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Publica y acepta propuestas sin modificar suscripciones ni generar cobros.</summary>
[SuppressMessage("SonarAnalyzer.CSharp", "S107", Justification = "Constructor receives cohesive authentication dependencies through dependency injection.")]
public sealed class CustomProposalService(ICustomPlanRequestRepository customPlanRequestRepository, ICompanyRepository companyRepository, ISecurityRepository securityRepository, IUserRepository userRepository, ISubscriptionRepository subscriptionRepository, IPaymentApplicationRepository paymentApplicationRepository, CheckoutOptions options, TimeProvider clock) : ICustomProposalService
{
    /// <summary>Publica una propuesta inmutable para la solicitud indicada.</summary>
    public async Task<ApiResponse<CustomProposalDetail>> ProposeAsync(Guid operatorId, Guid requestId, CustomProposalInput input, CancellationToken cancellationToken = default)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        if (requestId == Guid.Empty || input is null || string.IsNullOrWhiteSpace(input.BasePlanCode) || input.BasePlanCode.Length > 20 || input.Price < 0 || input.Price > 9999999999999999.99m || decimal.Round(input.Price, 2) != input.Price || input.RenewalPrice is <= 0 or > 9999999999999999.99m || input.RenewalPrice is { } renewalPrice && decimal.Round(renewalPrice, 2) != renewalPrice || input.Currency != "PEN" || !Enum.IsDefined(input.Cycle) || input.MaxCompanies is <= 0 || input.MaxUsers is <= 0 || input.MaxDocuments is <= 0 || string.IsNullOrWhiteSpace(input.Terms) || input.Terms.Length > 2000 || input.Terms.Any(char.IsControl) || input.ExpiresAt.Kind != DateTimeKind.Utc || input.ExpiresAt <= now)
        {
            return ApiResponse<CustomProposalDetail>.Invalid("proposal", AppResponseMessages.BusinessErrors.Validation112, AppResponseCodes.Messages.BusinessErrors.Validation112);
        }

        var operatorName = await userRepository.GetByPublicIdAsync(operatorId, cancellationToken);
        if (operatorName is not { Active: true, MfaEnabled: true })
        {
            return ApiResponse<CustomProposalDetail>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden021, AppResponseCodes.Messages.BusinessErrors.Forbidden021);
        }

        var plan = (await subscriptionRepository.ListPlansAsync(cancellationToken)).FirstOrDefault(x => string.Equals(x.Code, input.BasePlanCode.Trim(), StringComparison.OrdinalIgnoreCase));
        if (plan is null || (input.Cycle == InvoiceSystemPE.Common.Enums.BillingCycle.Monthly ? plan.MonthlyPrice : plan.AnnualPrice) <= 0)
        {
            return ApiResponse<CustomProposalDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict136, AppResponseCodes.Messages.BusinessErrors.Conflict136);
        }

        var proposal = new CustomPlanProposal { BasePlanId = plan.Id, BasePlanCode = plan.Code, BasePlanName = plan.Name, Price = input.Price, RenewalPrice = input.RenewalPrice, Currency = input.Currency, Cycle = input.Cycle, MaxCompanies = input.MaxCompanies, MaxUsers = input.MaxUsers, MaxDocuments = input.MaxDocuments, AllowsApi = input.AllowsApi, Terms = input.Terms.Trim(), ExpiresAt = input.ExpiresAt, CreatedAt = now, CreatedBy = operatorId };
        var saved = await customPlanRequestRepository.ProposeAsync(requestId, proposal, cancellationToken);
        return saved is null ? ApiResponse<CustomProposalDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict137, AppResponseCodes.Messages.BusinessErrors.Conflict137) : ApiResponse<CustomProposalDetail>.Ok(Map(saved), AppResponseMessages.EndpointOperations.PlatformRequestsCustomPlanPropose, AppResponseCodes.Messages.EndpointOperations.PlatformRequestsCustomPlanPropose);
    }

    /// <summary>Consulta la propuesta de una solicitud perteneciente a la cuenta.</summary>
    public async Task<ApiResponse<CustomProposalDetail>> GetAsync(int companyId, Guid userId, Guid requestId, CancellationToken cancellationToken = default)
    {
        var account = await OwnAccountAsync(companyId, userId, cancellationToken);
        if (account is null)
        {
            return ApiResponse<CustomProposalDetail>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden039, AppResponseCodes.Messages.BusinessErrors.Forbidden039);
        }

        var proposal = await customPlanRequestRepository.GetProposalAsync(account.Value, requestId, cancellationToken);
        return proposal is null ? ApiResponse<CustomProposalDetail>.NotFound(AppResponseMessages.BusinessErrors.NotFound034, AppResponseCodes.Messages.BusinessErrors.NotFound034) : ApiResponse<CustomProposalDetail>.Ok(Map(proposal), AppResponseMessages.EndpointOperations.RequestsCustomPlanGetProposal, AppResponseCodes.Messages.EndpointOperations.RequestsCustomPlanGetProposal);
    }

    /// <summary>Lista versiones anteriores y vigentes de una solicitud de la cuenta.</summary>
    public async Task<ApiResponse<IReadOnlyList<CustomProposalDetail>>> HistoryAsync(int companyId, Guid userId, Guid requestId, int beforeVersion, int limit, CancellationToken cancellationToken = default)
    {
        if (requestId == Guid.Empty || beforeVersion < 0 || limit is < 1 or > 100)
        {
            return ApiResponse<IReadOnlyList<CustomProposalDetail>>.Invalid("pagination", AppResponseMessages.BusinessErrors.Validation113, AppResponseCodes.Messages.BusinessErrors.Validation113);
        }

        var account = await OwnAccountAsync(companyId, userId, cancellationToken);
        if (account is null)
        {
            return ApiResponse<IReadOnlyList<CustomProposalDetail>>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden039, AppResponseCodes.Messages.BusinessErrors.Forbidden039);
        }

        var list = await customPlanRequestRepository.ProposalHistoryAsync(account.Value, requestId, beforeVersion, limit, cancellationToken);
        return ApiResponse<IReadOnlyList<CustomProposalDetail>>.Ok([.. list.Select(Map)], AppResponseMessages.EndpointOperations.RequestsCustomPlanHistory, AppResponseCodes.Messages.EndpointOperations.RequestsCustomPlanHistory);
    }

    /// <summary>Acepta una propuesta vigente sin contratar ni iniciar un pago.</summary>
    public async Task<ApiResponse<CustomProposalDetail>> AcceptAsync(int companyId, Guid userId, Guid proposalId, bool accepts, CancellationToken cancellationToken = default)
    {
        if (!accepts || proposalId == Guid.Empty)
        {
            return ApiResponse<CustomProposalDetail>.Invalid("accepts", AppResponseMessages.BusinessErrors.Validation114, AppResponseCodes.Messages.BusinessErrors.Validation114);
        }

        var account = await OwnAccountAsync(companyId, userId, cancellationToken);
        if (account is null)
        {
            return ApiResponse<CustomProposalDetail>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden040, AppResponseCodes.Messages.BusinessErrors.Forbidden040);
        }

        var proposal = await customPlanRequestRepository.AcceptProposalAsync(account.Value, proposalId, userId, clock.GetUtcNow().UtcDateTime, cancellationToken);
        return proposal is null ? ApiResponse<CustomProposalDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict138, AppResponseCodes.Messages.BusinessErrors.Conflict138) : ApiResponse<CustomProposalDetail>.Ok(Map(proposal), AppResponseMessages.EndpointOperations.RequestsCustomPlanAccept, AppResponseCodes.Messages.EndpointOperations.RequestsCustomPlanAccept);
    }

    /// <summary>Crea una orden desde una propuesta aceptada, sin activar la suscripción.</summary>
    public async Task<ApiResponse<SubscriptionOrderDetail>> CreateOrderAsync(int companyId, Guid userId, Guid proposalId, Guid idempotencyKey, CancellationToken cancellationToken = default)
    {
        if (proposalId == Guid.Empty || idempotencyKey == Guid.Empty)
        {
            return ApiResponse<SubscriptionOrderDetail>.Invalid("idempotencyKey", AppResponseMessages.BusinessErrors.Validation115, AppResponseCodes.Messages.BusinessErrors.Validation115);
        }

        var account = await OwnAccountAsync(companyId, userId, cancellationToken);
        if (account is null)
        {
            return ApiResponse<SubscriptionOrderDetail>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden041, AppResponseCodes.Messages.BusinessErrors.Forbidden041);
        }

        var order = await customPlanRequestRepository.CreateOrderAsync(account.Value, proposalId, userId, idempotencyKey, clock.GetUtcNow().UtcDateTime, cancellationToken);
        if (order is null)
        {
            return ApiResponse<SubscriptionOrderDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict139, AppResponseCodes.Messages.BusinessErrors.Conflict139);
        }

        return ApiResponse<SubscriptionOrderDetail>.Ok(new SubscriptionOrderDetail(order.PublicId, order.PlanCode, order.PlanName, Enum.Parse<InvoiceSystemPE.Common.Enums.BillingCycle>(order.Cycle), order.Amount, order.CreatedAt, order.MaxCompanies, order.MaxUsers, order.MaxMonthlyDocuments, order.AllowsApi, order.ChangeOnFinish, order.ProposedStart, order.ProposedEnd, order.ProposedCredit, order.ProposedCost, order.QuoteExpiresAt, order.ProposedPeriodPrice, order.PromoDiscount, true), AppResponseMessages.EndpointOperations.RequestsCustomPlanCreateOrder, AppResponseCodes.Messages.EndpointOperations.RequestsCustomPlanCreateOrder);
    }

    /// <summary>Crea una orden inmediata tras confirmar y recalcular la cotización.</summary>
    public async Task<ApiResponse<SubscriptionOrderDetail>> CreateImmediateOrderAsync(int companyId, Guid userId, CustomImmediateOrderInput input, CancellationToken cancellationToken = default)
    {
        var quote = input?.Quote;
        var now = clock.GetUtcNow().UtcDateTime;
        if (input is not { Accepts: true } || input.IdempotencyKey == Guid.Empty || quote is null || quote.ProposalId == Guid.Empty || quote.QueriedAt.Kind != DateTimeKind.Utc
            || quote.QueriedAt > now || quote.PeriodEnd <= now || options.ValidityMinutes is <= 0 or > 525600 || quote.QueriedAt > DateTime.MaxValue.AddMinutes(-options.ValidityMinutes))
        {
            return ApiResponse<SubscriptionOrderDetail>.Invalid("quote", AppResponseMessages.BusinessErrors.Validation116, AppResponseCodes.Messages.BusinessErrors.Validation116);
        }

        var account = await OwnAccountAsync(companyId, userId, cancellationToken);
        if (account is null)
        {
            return ApiResponse<SubscriptionOrderDetail>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden041, AppResponseCodes.Messages.BusinessErrors.Forbidden041);
        }

        var expires = quote.QueriedAt.AddMinutes(options.ValidityMinutes);
        if (quote.PeriodEnd < expires)
        {
            expires = quote.PeriodEnd;
        }

        var data = new ImmediateCustomOrderRequest(account.Value, quote.ProposalId, userId, input.IdempotencyKey, quote.QueriedAt, quote.PeriodEnd, quote.CyclePrice, quote.ConsumedNotCredit, quote.ProportionalCost, quote.ReferentialAmount, expires);
        var order = await customPlanRequestRepository.CreateImmediateOrderAsync(data, now, cancellationToken);
        if (order is null)
        {
            return ApiResponse<SubscriptionOrderDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict140, AppResponseCodes.Messages.BusinessErrors.Conflict140);
        }

        return ApiResponse<SubscriptionOrderDetail>.Ok(new SubscriptionOrderDetail(order.PublicId, order.PlanCode, order.PlanName, Enum.Parse<InvoiceSystemPE.Common.Enums.BillingCycle>(order.Cycle), order.Amount, order.CreatedAt, order.MaxCompanies, order.MaxUsers, order.MaxMonthlyDocuments, order.AllowsApi, order.ChangeOnFinish, order.ProposedStart, order.ProposedEnd, order.ProposedCredit, order.ProposedCost, order.QuoteExpiresAt, order.ProposedPeriodPrice, order.PromoDiscount, true), AppResponseMessages.EndpointOperations.RequestsCustomPlanCreateOrderImmediate, AppResponseCodes.Messages.EndpointOperations.RequestsCustomPlanCreateOrderImmediate);
    }

    /// <summary>Aplica una propuesta gratuita aceptada sin crear un pago.</summary>
    public async Task<ApiResponse<bool>> ApplyFreeAsync(int companyId, Guid userId, Guid orderId, bool accepts, CancellationToken cancellationToken = default)
    {
        if (!accepts || orderId == Guid.Empty)
        {
            return ApiResponse<bool>.Invalid("accepts", AppResponseMessages.BusinessErrors.Validation117, AppResponseCodes.Messages.BusinessErrors.Validation117);
        }

        var account = await OwnAccountAsync(companyId, userId, cancellationToken);
        if (account is null)
        {
            return ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden042, AppResponseCodes.Messages.BusinessErrors.Forbidden042);
        }

        var period = await paymentApplicationRepository.ApplyFreeProposalAsync(account.Value, orderId, userId, clock.GetUtcNow().UtcDateTime, cancellationToken);
        return period is null ? ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict141, AppResponseCodes.Messages.BusinessErrors.Conflict141) : ApiResponse<bool>.Ok(true, AppResponseMessages.EndpointOperations.RequestsCustomPlanApplyFree, AppResponseCodes.Messages.EndpointOperations.RequestsCustomPlanApplyFree);
    }

    private async Task<int?> OwnAccountAsync(int companyId, Guid userId, CancellationToken cancellationToken)
    {
        return await companyRepository.IsOwnerAsync(companyId, userId, cancellationToken) ? await securityRepository.CompanyAccountAsync(companyId, cancellationToken) : null;
    }

    internal static CustomProposalDetail Map(CustomPlanProposal p)
    {
        return new CustomProposalDetail(p.PublicId, p.Version, p.BasePlanCode, p.BasePlanName, p.Price, p.Currency, p.Cycle, p.MaxCompanies, p.MaxUsers, p.MaxDocuments, p.AllowsApi, p.Terms, p.ExpiresAt, p.CreatedAt, p.AcceptedAt, p.ReplacedAt, p.RenewalPrice);
    }
}