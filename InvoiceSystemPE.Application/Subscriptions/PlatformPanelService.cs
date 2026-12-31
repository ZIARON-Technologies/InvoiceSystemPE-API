using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Consulta auditada de indicadores administrativos.</summary>
public sealed class PlatformPanelService(IPlatformPanelRepository platformPanelRepository, IUserRepository userRepository, IAuditLog audit, TimeProvider clock, IPaymentApplicationRepository paymentApplicationRepository) : IPlatformPanelService
{
    /// <summary>Mensaje de autorización para la operación.</summary>
    private const string AvailableNotOperatorMessage = AppResponseMessages.SharedErrors.OperatorUnavailable;

    /// <summary>Consulta los pagos verificados de una cuenta.</summary>
    public async Task<ApiResponse<Page<PlatformAccountPaymentDetail>>> ListAccountPaymentsAsync(Guid operatorId, Guid accountId, int pageNumber, int size, CancellationToken cancellationToken = default)
    {
        if (accountId == Guid.Empty || pageNumber < 1 || size is < 1 or > 100 || (long)(pageNumber - 1) * size > int.MaxValue)
        {
            return ApiResponse<Page<PlatformAccountPaymentDetail>>.Invalid("query", AppResponseMessages.BusinessErrors.Validation102, AppResponseCodes.Messages.BusinessErrors.Validation102);
        }

        var operatorName = await userRepository.GetByPublicIdAsync(operatorId, cancellationToken);
        if (operatorName is not { Active: true, MfaEnabled: true })
        {
            return ApiResponse<Page<PlatformAccountPaymentDetail>>.Forbidden(AvailableNotOperatorMessage, AppResponseCodes.Messages.SharedErrors.OperatorUnavailable);
        }

        var (exists, items, total) = await platformPanelRepository.ListAccountPaymentsAsync(accountId, pageNumber, size, cancellationToken);
        await audit.RegisterAsync(new AuditLog { UserId = operatorName.Id, Action = "platform.accounts.payments.list", Entity = nameof(Account), EntityId = accountId.ToString(), Date = clock.GetUtcNow().UtcDateTime }, cancellationToken);
        if (!exists)
        {
            return ApiResponse<Page<PlatformAccountPaymentDetail>>.NotFound(AppResponseMessages.BusinessErrors.NotFound033, AppResponseCodes.Messages.BusinessErrors.NotFound033);
        }

        return ApiResponse<Page<PlatformAccountPaymentDetail>>.Ok(new Page<PlatformAccountPaymentDetail>(items, total, pageNumber, size), AppResponseMessages.EndpointOperations.PlatformPanelListPaymentsAccount, AppResponseCodes.Messages.EndpointOperations.PlatformPanelListPaymentsAccount);
    }

    /// <summary>Consulta el historial comercial de una cuenta.</summary>
    public async Task<ApiResponse<Page<PlatformAccountPeriodDetail>>> ListAccountPeriodsAsync(Guid operatorId, Guid accountId, int pageNumber, int size, CancellationToken cancellationToken = default)
    {
        if (accountId == Guid.Empty || pageNumber < 1 || size is < 1 or > 100 || (long)(pageNumber - 1) * size > int.MaxValue)
        {
            return ApiResponse<Page<PlatformAccountPeriodDetail>>.Invalid("query", AppResponseMessages.BusinessErrors.Validation102, AppResponseCodes.Messages.BusinessErrors.Validation102);
        }

        var operatorName = await userRepository.GetByPublicIdAsync(operatorId, cancellationToken);
        if (operatorName is not { Active: true, MfaEnabled: true })
        {
            return ApiResponse<Page<PlatformAccountPeriodDetail>>.Forbidden(AvailableNotOperatorMessage, AppResponseCodes.Messages.SharedErrors.OperatorUnavailable);
        }

        var (exists, items, total) = await platformPanelRepository.ListAccountPeriodsAsync(accountId, pageNumber, size, cancellationToken);
        await audit.RegisterAsync(new AuditLog { UserId = operatorName.Id, Action = "platform.accounts.periods.list", Entity = nameof(Account), EntityId = accountId.ToString(), Date = clock.GetUtcNow().UtcDateTime }, cancellationToken);
        if (!exists)
        {
            return ApiResponse<Page<PlatformAccountPeriodDetail>>.NotFound(AppResponseMessages.BusinessErrors.NotFound033, AppResponseCodes.Messages.BusinessErrors.NotFound033);
        }

        return ApiResponse<Page<PlatformAccountPeriodDetail>>.Ok(new Page<PlatformAccountPeriodDetail>(items, total, pageNumber, size), AppResponseMessages.EndpointOperations.PlatformPanelListPeriodsAccount, AppResponseCodes.Messages.EndpointOperations.PlatformPanelListPeriodsAccount);
    }

    /// <summary>Lista operaciones de tarjeta pendientes para revisión administrativa.</summary>
    public async Task<ApiResponse<Page<PendingCardDetail>>> ListPendingCardsAsync(Guid operatorId, int pageNumber, int size, CancellationToken cancellationToken = default)
    {
        if (pageNumber < 1 || size is < 1 or > 100 || (long)(pageNumber - 1) * size > int.MaxValue)
        {
            return ApiResponse<Page<PendingCardDetail>>.Invalid("paginacion", AppResponseMessages.BusinessErrors.Validation103, AppResponseCodes.Messages.BusinessErrors.Validation103);
        }

        var operatorName = await userRepository.GetByPublicIdAsync(operatorId, cancellationToken);
        if (operatorName is not { Active: true, MfaEnabled: true })
        {
            return ApiResponse<Page<PendingCardDetail>>.Forbidden(AvailableNotOperatorMessage, AppResponseCodes.Messages.SharedErrors.OperatorUnavailable);
        }

        var (items, total) = await platformPanelRepository.ListPendingCardsAsync(pageNumber, size, cancellationToken);
        await audit.RegisterAsync(new AuditLog { UserId = operatorName.Id, Action = "platform.cards.pendingItems.list", Entity = nameof(PaymentCard), Date = clock.GetUtcNow().UtcDateTime }, cancellationToken);
        return ApiResponse<Page<PendingCardDetail>>.Ok(new Page<PendingCardDetail>(items, total, pageNumber, size), AppResponseMessages.EndpointOperations.PlatformPanelListCardsPending, AppResponseCodes.Messages.EndpointOperations.PlatformPanelListCardsPending);
    }

    /// <summary>Lista intentos pendientes sin exponer datos sensibles.</summary>
    public async Task<ApiResponse<Page<PendingAttemptDetail>>> ListPendingAttemptsAsync(Guid operatorId, int pageNumber, int size, CancellationToken cancellationToken = default)
    {
        if (pageNumber < 1 || size is < 1 or > 100 || (long)(pageNumber - 1) * size > int.MaxValue)
        {
            return ApiResponse<Page<PendingAttemptDetail>>.Invalid("paginacion", AppResponseMessages.BusinessErrors.Validation103, AppResponseCodes.Messages.BusinessErrors.Validation103);
        }

        var operatorName = await userRepository.GetByPublicIdAsync(operatorId, cancellationToken);
        if (operatorName is not { Active: true, MfaEnabled: true })
        {
            return ApiResponse<Page<PendingAttemptDetail>>.Forbidden(AvailableNotOperatorMessage, AppResponseCodes.Messages.SharedErrors.OperatorUnavailable);
        }

        var (items, total) = await platformPanelRepository.ListPendingAttemptsAsync(pageNumber, size, cancellationToken);
        await audit.RegisterAsync(new AuditLog { UserId = operatorName.Id, Action = "platform.payments.attempts.list", Entity = nameof(PaymentAttempt), Date = clock.GetUtcNow().UtcDateTime }, cancellationToken);
        return ApiResponse<Page<PendingAttemptDetail>>.Ok(new Page<PendingAttemptDetail>(items, total, pageNumber, size), AppResponseMessages.EndpointOperations.PlatformPanelListAttemptsPending, AppResponseCodes.Messages.EndpointOperations.PlatformPanelListAttemptsPending);
    }

    /// <summary>Registra la revisión sin reactivar la suscripción.</summary>
    public async Task<ApiResponse<bool>> ReviewIncidentAsync(Guid operatorId, Guid paymentId, IncidentReviewRequest request, CancellationToken cancellationToken = default)
    {
        var reason = request?.Reason?.Trim();
        if (paymentId == Guid.Empty || string.IsNullOrWhiteSpace(reason) || reason.Length > 500)
        {
            return ApiResponse<bool>.Invalid("reason", AppResponseMessages.BusinessErrors.Validation104, AppResponseCodes.Messages.BusinessErrors.Validation104);
        }

        var operatorName = await userRepository.GetByPublicIdAsync(operatorId, cancellationToken);
        if (operatorName is not { Active: true, MfaEnabled: true })
        {
            return ApiResponse<bool>.Forbidden(AvailableNotOperatorMessage, AppResponseCodes.Messages.SharedErrors.OperatorUnavailable);
        }

        var reviewed = await paymentApplicationRepository.RegisterReviewAsync(paymentId, operatorName.Id, reason, clock.GetUtcNow().UtcDateTime, cancellationToken);
        return reviewed ? ApiResponse<bool>.Ok(true, AppResponseMessages.EndpointOperations.PlatformPanelReviewIncident, AppResponseCodes.Messages.EndpointOperations.PlatformPanelReviewIncident) : ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict125, AppResponseCodes.Messages.BusinessErrors.Conflict125);
    }

    /// <summary>Rehabilita los períodos bloqueados de una cuenta cuyas incidencias ya fueron revisadas.</summary>
    public async Task<ApiResponse<int>> ReinstatePeriodsAsync(Guid operatorId, Guid accountId, IncidentReviewRequest request, CancellationToken cancellationToken = default)
    {
        var reason = request?.Reason?.Trim();
        if (accountId == Guid.Empty || string.IsNullOrWhiteSpace(reason) || reason.Length > 500)
        {
            return ApiResponse<int>.Invalid("reason", AppResponseMessages.BusinessErrors.Validation104, AppResponseCodes.Messages.BusinessErrors.Validation104);
        }

        var operatorName = await userRepository.GetByPublicIdAsync(operatorId, cancellationToken);
        if (operatorName is not { Active: true, MfaEnabled: true })
        {
            return ApiResponse<int>.Forbidden(AvailableNotOperatorMessage, AppResponseCodes.Messages.SharedErrors.OperatorUnavailable);
        }

        var reinstated = await paymentApplicationRepository.ReinstatePeriodsAsync(accountId, operatorName.Id, reason, clock.GetUtcNow().UtcDateTime, cancellationToken);
        return reinstated > 0 ? ApiResponse<int>.Ok(reinstated, AppResponseMessages.EndpointOperations.PlatformPanelReinstatePeriods, AppResponseCodes.Messages.EndpointOperations.PlatformPanelReinstatePeriods) : ApiResponse<int>.Conflict(AppResponseMessages.BusinessErrors.Conflict178, AppResponseCodes.Messages.BusinessErrors.Conflict178);
    }

    /// <summary>Lista las incidencias de pago pendientes y audita la consulta.</summary>
    public async Task<ApiResponse<Page<PaymentIncidentDetail>>> ListIncidentsAsync(Guid operatorId, int pageNumber, int size, CancellationToken cancellationToken = default)
    {
        if (pageNumber < 1 || size is < 1 or > 100 || (long)(pageNumber - 1) * size > int.MaxValue)
        {
            return ApiResponse<Page<PaymentIncidentDetail>>.Invalid("paginacion", AppResponseMessages.BusinessErrors.Validation103, AppResponseCodes.Messages.BusinessErrors.Validation103);
        }

        var operatorName = await userRepository.GetByPublicIdAsync(operatorId, cancellationToken);
        if (operatorName is not { Active: true, MfaEnabled: true })
        {
            return ApiResponse<Page<PaymentIncidentDetail>>.Forbidden(AvailableNotOperatorMessage, AppResponseCodes.Messages.SharedErrors.OperatorUnavailable);
        }

        var (items, total) = await platformPanelRepository.ListIncidentsAsync(pageNumber, size, cancellationToken);
        await audit.RegisterAsync(new AuditLog { UserId = operatorName.Id, Action = "platform.payments.incidents.list", Entity = nameof(VerifiedPayment), Date = clock.GetUtcNow().UtcDateTime }, cancellationToken);

        return ApiResponse<Page<PaymentIncidentDetail>>.Ok(new Page<PaymentIncidentDetail>(items, total, pageNumber, size), AppResponseMessages.EndpointOperations.PlatformPanelListIncidents, AppResponseCodes.Messages.EndpointOperations.PlatformPanelListIncidents);
    }

    /// <summary>Lista cuentas y suscripción actual para el operador de plataforma.</summary>
    public async Task<ApiResponse<Page<PlatformAccountDetail>>> ListAccountsAsync(Guid operatorId, string text, PlatformAccountStatus? status, int? expireInDays, int pageNumber, int size, CancellationToken cancellationToken = default)
    {
        text = text?.Trim();
        if (text?.Length > 100 || status is not null && !Enum.IsDefined(status.Value) || expireInDays is < 1 or > 365 || pageNumber < 1 || size is < 1 or > 100 || (long)(pageNumber - 1) * size > int.MaxValue)
        {
            return ApiResponse<Page<PlatformAccountDetail>>.Invalid("filters", AppResponseMessages.BusinessErrors.Validation105, AppResponseCodes.Messages.BusinessErrors.Validation105);
        }

        var operatorName = await userRepository.GetByPublicIdAsync(operatorId, cancellationToken);
        if (operatorName is not { Active: true, MfaEnabled: true })
        {
            return ApiResponse<Page<PlatformAccountDetail>>.Forbidden(AvailableNotOperatorMessage, AppResponseCodes.Messages.SharedErrors.OperatorUnavailable);
        }

        var now = clock.GetUtcNow().UtcDateTime;
        var (items, total) = await platformPanelRepository.ListAccountsAsync(text, status, expireInDays, pageNumber, size, now, cancellationToken);
        await audit.RegisterAsync(new AuditLog { UserId = operatorName.Id, Action = "platform.accounts.list", Entity = nameof(Account), Date = now }, cancellationToken);

        return ApiResponse<Page<PlatformAccountDetail>>.Ok(new Page<PlatformAccountDetail>(items, total, pageNumber, size), AppResponseMessages.EndpointOperations.PlatformPanelListAccounts, AppResponseCodes.Messages.EndpointOperations.PlatformPanelListAccounts);
    }

    /// <summary>Obtiene indicadores y audita la consulta del operador.</summary>
    public async Task<ApiResponse<PlatformSummary>> GetAsync(Guid operatorId, CancellationToken cancellationToken = default)
    {
        var operatorName = await userRepository.GetByPublicIdAsync(operatorId, cancellationToken);
        if (operatorName is not { Active: true, MfaEnabled: true })
        {
            return ApiResponse<PlatformSummary>.Forbidden(AvailableNotOperatorMessage, AppResponseCodes.Messages.SharedErrors.OperatorUnavailable);
        }

        var now = clock.GetUtcNow().UtcDateTime;
        var summary = await platformPanelRepository.GetAsync(now, cancellationToken);
        await audit.RegisterAsync(new AuditLog { UserId = operatorName.Id, Action = "platform.panel.query", Entity = nameof(Account), Date = now }, cancellationToken);

        return ApiResponse<PlatformSummary>.Ok(summary, AppResponseMessages.EndpointOperations.PlatformPanelGet, AppResponseCodes.Messages.EndpointOperations.PlatformPanelGet);
    }

    /// <summary>Altas, primeras contrataciones, vencimientos sin renovar y cobros de los últimos meses (de 3 a 24).</summary>
    public async Task<ApiResponse<IReadOnlyList<PlatformMonthlyTrend>>> TrendsAsync(Guid operatorId, int months, CancellationToken cancellationToken = default)
    {
        var operatorName = await userRepository.GetByPublicIdAsync(operatorId, cancellationToken);
        if (operatorName is not { Active: true, MfaEnabled: true })
        {
            return ApiResponse<IReadOnlyList<PlatformMonthlyTrend>>.Forbidden(AvailableNotOperatorMessage, AppResponseCodes.Messages.SharedErrors.OperatorUnavailable);
        }

        var now = clock.GetUtcNow().UtcDateTime;
        var trends = await platformPanelRepository.TrendsAsync(Math.Clamp(months, 3, 24), now, cancellationToken);
        await audit.RegisterAsync(new AuditLog { UserId = operatorName.Id, Action = "platform.panel.trends", Entity = nameof(Account), Date = now }, cancellationToken);

        return ApiResponse<IReadOnlyList<PlatformMonthlyTrend>>.Ok(trends, AppResponseMessages.EndpointOperations.PlatformPanelTrends, AppResponseCodes.Messages.EndpointOperations.PlatformPanelTrends);
    }
}