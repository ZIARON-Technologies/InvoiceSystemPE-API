using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Sunat;
using InvoiceSystemPE.Application.Localization;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>
/// Implementación de <see cref="ISubscriptionService"/>.
/// </summary>
public sealed class SubscriptionService(ISubscriptionRepository subscriptionRepository, ISecurityRepository securityRepository, IRequestLanguage requestLanguage, TimeProvider clock) : ISubscriptionService
{
    /// <summary>
    /// Identifica la capacidad de crear empresas según el plan contratado.
    /// </summary>
    private const string CompanyAction = "companies";

    /// <summary>
    /// Identifica la capacidad de agregar usuarios según el plan contratado.
    /// </summary>
    private const string UserAction = "users";

    /// <summary>
    /// Identifica la capacidad de emitir comprobantes según el plan contratado.
    /// </summary>
    private const string DocumentAction = "documents";

    /// <summary>
    /// Identifica la capacidad de consumir la API pública según el plan contratado.
    /// </summary>
    private const string ApiAction = "api";

    /// <summary>Lista los planes comerciales activos sin revelar datos de otras cuentas.</summary>
    public async Task<ApiResponse<IReadOnlyList<AvailablePlan>>> ListPlansAsync(CancellationToken cancellationToken = default)
    {
        var plans = await subscriptionRepository.ListPlansAsync(cancellationToken);
        var language = await requestLanguage.GetAsync(cancellationToken);
        IReadOnlyList<AvailablePlan> available =
        [
            .. plans.Select(p =>
            {
                var (name, description, benefits) = PlanTexts.For(p, language);
                return new AvailablePlan(p.Code, name, description, p.MonthlyPrice, p.AnnualPrice, p.Recommended, p.MaxCompanies, p.MaxUsers, p.MaxMonthlyDocuments, p.AllowsApi, benefits);
            }),
        ];

        return ApiResponse<IReadOnlyList<AvailablePlan>>.Ok(available, AppResponseMessages.EndpointOperations.SubscriptionListPlans, AppResponseCodes.Messages.EndpointOperations.SubscriptionListPlans);
    }


    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<PlanStatus>> GetAsync(int companyId, CancellationToken cancellationToken = default)
    {
        if (await securityRepository.CompanyAccountAsync(companyId, cancellationToken) is not { } account)
        {
            return ApiResponse<PlanStatus>.NotFound(AppResponseMessages.BusinessErrors.NotFound004, AppResponseCodes.Messages.BusinessErrors.NotFound004);
        }
        var status = await StatusAsync(account, cancellationToken);

        return status is null ? ApiResponse<PlanStatus>.Conflict(AppResponseMessages.BusinessErrors.Conflict162, AppResponseCodes.Messages.BusinessErrors.Conflict162) : ApiResponse<PlanStatus>.Ok(status, AppResponseMessages.EndpointOperations.SubscriptionGet, AppResponseCodes.Messages.EndpointOperations.SubscriptionGet);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="accountId">Valor de entrada 'accountId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<bool>> CanCreateCompanyAsync(int accountId, CancellationToken cancellationToken = default)
    {
        return await ValidateAsync(accountId, CompanyAction, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="accountId">Valor de entrada 'accountId'.</param>
    /// <param name="userId">Persona que recibirá el acceso, o <see langword="null"/> si es nueva.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<bool>> CanAddUserAsync(int accountId, int? userId, CancellationToken cancellationToken = default)
    {
        var quotaUsaAlready = userId is { } id && await subscriptionRepository.QuotaUsaUserAsync(accountId, id, cancellationToken);

        return await ValidateAsync(accountId, UserAction, cancellationToken, quotaUsaAlready);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<bool>> CanIssueAsync(int companyId, CancellationToken cancellationToken = default)
    {
        return await ValidateCompanyAsync(companyId, DocumentAction, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<bool>> CanUseApiAsync(int companyId, CancellationToken cancellationToken = default)
    {
        return await ValidateCompanyAsync(companyId, ApiAction, cancellationToken);
    }

    /// <summary>
    /// Valida la información recibida.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="action">Valor de entrada 'action'.</param>
    /// <param name="ct">Valor de entrada 'ct'.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task<ApiResponse<bool>> ValidateCompanyAsync(int companyId, string action, CancellationToken ct)
    {
        return await securityRepository.CompanyAccountAsync(companyId, ct) is { } account ? await ValidateAsync(account, action, ct) : ApiResponse<bool>.NotFound(AppResponseMessages.BusinessErrors.NotFound004, AppResponseCodes.Messages.BusinessErrors.NotFound004);
    }

    /// <summary>
    /// Valida la información recibida.
    /// </summary>
    /// <param name="accountId">Valor de entrada 'accountId'.</param>
    /// <param name="action">Valor de entrada 'action'.</param>
    /// <param name="ct">Valor de entrada 'ct'.</param>
    /// <param name="includedAlreadyUser">Indica si el usuario ya consume un cupo de la cuenta.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task<ApiResponse<bool>> ValidateAsync(int accountId, string action, CancellationToken ct, bool includedAlreadyUser = false)
    {
        var status = await StatusAsync(accountId, ct);
        if (status is null || status.Status is not (SubscriptionStatus.Test or SubscriptionStatus.Active))
        {
            return ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden050, AppResponseCodes.Messages.BusinessErrors.Forbidden050);
        }

        if (action == ApiAction && (status.Status == SubscriptionStatus.Test || !status.AllowsApi))
        {
            return ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden051, AppResponseCodes.Messages.BusinessErrors.Forbidden051);
        }

        if (action == CompanyAction && status.MaxCompanies is { } companies && status.UsedCompanies >= companies)
        {
            return ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden052, AppResponseCodes.Messages.BusinessErrors.Forbidden052);
        }

        if (action == UserAction && !includedAlreadyUser && status.MaxUsers is { } users && status.UsedUsers >= users)
        {
            return ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden053, AppResponseCodes.Messages.BusinessErrors.Forbidden053);
        }

        if (action == DocumentAction && status.MaxMonthlyDocuments is { } documents && status.UsedMonthDocuments >= documents)
        {
            return ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden054, AppResponseCodes.Messages.BusinessErrors.Forbidden054);
        }

        if (action == DocumentAction && status.Status == SubscriptionStatus.Test && status.DocumentTestLimit is { } testLimit && status.UsedTestDocuments >= testLimit)
        {
            return ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden055, AppResponseCodes.Messages.BusinessErrors.Forbidden055);
        }

        return ApiResponse<bool>.Ok(true);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="accountId">Valor de entrada 'accountId'.</param>
    /// <param name="ct">Valor de entrada 'ct'.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task<PlanStatus> StatusAsync(int accountId, CancellationToken ct)
    {
        var subscription = await subscriptionRepository.CurrentAsync(accountId, ct);
        if (subscription is null)
        {
            return null;
        }
        var now = clock.GetUtcNow().UtcDateTime;
        var expired = subscription.Status switch
        {
            SubscriptionStatus.Test => subscription.TestEnd is not { } testEnd || testEnd <= now,
            SubscriptionStatus.Active => subscription.EndDate is { } end && end <= now,
            _ => false
        };
        var status = subscription.Status;
        if (subscription.SubscriptionPeriod?.BlockedByPayment == true)
        {
            status = SubscriptionStatus.Suspended;
        }
        else if (expired)
        {
            status = SubscriptionStatus.Expired;
        }

        var (from, until) = PeruTime.CurrentMonthUtc(clock);
        var use = await subscriptionRepository.UsagesAsync(accountId, from, until, ct);
        int? usedInTest = null;
        if (subscription.Status == SubscriptionStatus.Test && subscription.DocumentTestLimit is not null)
        {
            var testUsage = await subscriptionRepository.UsagesAsync(accountId, subscription.StartDate, now.AddTicks(1), ct);
            usedInTest = testUsage.MonthDocuments;
        }
        var plan = subscription.Plan;

        var period = subscription.SubscriptionPeriod;

        return period is null
            ? new PlanStatus(plan.Code, plan.Name, status, subscription.TestEnd, subscription.EndDate, plan.MaxCompanies, plan.MaxUsers, plan.MaxMonthlyDocuments, subscription.Status != SubscriptionStatus.Test && plan.AllowsApi, use.Companies, use.Users, use.MonthDocuments, subscription.DocumentTestLimit, usedInTest)
            : new PlanStatus(period.PlanCode, period.PlanName, status, subscription.TestEnd, subscription.EndDate, period.MaxCompanies, period.MaxUsers, period.MaxMonthlyDocuments, subscription.Status != SubscriptionStatus.Test && period.AllowsApi, use.Companies, use.Users, use.MonthDocuments, subscription.DocumentTestLimit, usedInTest, period.Cycle, period.CustomProposalId is not null);
    }
}