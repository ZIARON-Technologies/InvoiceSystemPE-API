using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Indicadores administrativos de la plataforma.</summary>
public interface IPlatformPanelService
{
    /// <summary>Consulta los pagos verificados de una cuenta.</summary>
    Task<ApiResponse<Page<PlatformAccountPaymentDetail>>> ListAccountPaymentsAsync(Guid operatorId, Guid accountId, int pageNumber, int size, CancellationToken cancellationToken = default);

    /// <summary>Consulta el historial comercial de una cuenta.</summary>
    Task<ApiResponse<Page<PlatformAccountPeriodDetail>>> ListAccountPeriodsAsync(Guid operatorId, Guid accountId, int pageNumber, int size, CancellationToken cancellationToken = default);

    /// <summary>Lista operaciones de tarjeta pendientes para revisión administrativa.</summary>
    Task<ApiResponse<Page<PendingCardDetail>>> ListPendingCardsAsync(Guid operatorId, int pageNumber, int size, CancellationToken cancellationToken = default);

    /// <summary>Lista intentos pendientes sin exponer datos sensibles.</summary>
    Task<ApiResponse<Page<PendingAttemptDetail>>> ListPendingAttemptsAsync(Guid operatorId, int pageNumber, int size, CancellationToken cancellationToken = default);

    /// <summary>Registra la revisión sin reactivar la suscripción.</summary>
    Task<ApiResponse<bool>> ReviewIncidentAsync(Guid operatorId, Guid paymentId, IncidentReviewRequest request, CancellationToken cancellationToken = default);

    /// <summary>Rehabilita los períodos bloqueados de una cuenta cuyas incidencias ya fueron revisadas.</summary>
    Task<ApiResponse<int>> ReinstatePeriodsAsync(Guid operatorId, Guid accountId, IncidentReviewRequest request, CancellationToken cancellationToken = default);

    /// <summary>Lista las incidencias de pago pendientes y audita la consulta.</summary>
    Task<ApiResponse<Page<PaymentIncidentDetail>>> ListIncidentsAsync(Guid operatorId, int pageNumber, int size, CancellationToken cancellationToken = default);

    /// <summary>Obtiene indicadores y audita la consulta del operador.</summary>
    Task<ApiResponse<PlatformSummary>> GetAsync(Guid operatorId, CancellationToken cancellationToken = default);

    /// <summary>Altas, primeras contrataciones, vencimientos sin renovar y cobros de los últimos meses (de 3 a 24).</summary>
    Task<ApiResponse<IReadOnlyList<PlatformMonthlyTrend>>> TrendsAsync(Guid operatorId, int months, CancellationToken cancellationToken = default);

    /// <summary>Lista cuentas y suscripción actual para el operador de plataforma.</summary>
    Task<ApiResponse<Page<PlatformAccountDetail>>> ListAccountsAsync(Guid operatorId, string text, PlatformAccountStatus? status, int? expireInDays, int pageNumber, int size, CancellationToken cancellationToken = default);
}