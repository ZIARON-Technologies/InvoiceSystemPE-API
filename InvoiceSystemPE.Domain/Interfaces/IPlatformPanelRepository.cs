using InvoiceSystemPE.Domain.Models;
namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Calcula indicadores agregados para operadores de plataforma.</summary>
public interface IPlatformPanelRepository
{
    /// <summary>Lista pagos verificados de una cuenta, sin datos del medio de pago.</summary>
    Task<(bool Exists, IReadOnlyList<PlatformAccountPaymentDetail> Items, int Total)> ListAccountPaymentsAsync(Guid accountId, int pageNumber, int size, CancellationToken cancellationToken = default);

    /// <summary>Lista períodos contratados de una cuenta existente, sin referencias de pago.</summary>
    Task<(bool Exists, IReadOnlyList<PlatformAccountPeriodDetail> Items, int Total)> ListAccountPeriodsAsync(Guid accountId, int pageNumber, int size, CancellationToken cancellationToken = default);

    /// <summary>Lista operaciones de tarjeta sin resolver sin exponer referencias protegidas.</summary>
    Task<(IReadOnlyList<PendingCardDetail> Items, int Total)> ListPendingCardsAsync(int pageNumber, int size, CancellationToken cancellationToken = default);

    /// <summary>Lista intentos sin período aplicado para su seguimiento administrativo.</summary>
    Task<(IReadOnlyList<PendingAttemptDetail> Items, int Total)> ListPendingAttemptsAsync(int pageNumber, int size, CancellationToken cancellationToken = default);

    /// <summary>Lista incidencias pendientes sin datos de tarjeta.</summary>
    Task<(IReadOnlyList<PaymentIncidentDetail> Items, int Total)> ListIncidentsAsync(int pageNumber, int size, CancellationToken cancellationToken = default);

    /// <summary>Consulta estados e importes aplicados sin exponer información de tarjetas.</summary>
    Task<PlatformSummary> GetAsync(DateTime nowUtc, CancellationToken cancellationToken = default);

    /// <summary>Indicadores por mes calendario de Perú, del más antiguo al actual (incluido, hasta la fecha).</summary>
    Task<IReadOnlyList<PlatformMonthlyTrend>> TrendsAsync(int months, DateTime nowUtc, CancellationToken cancellationToken = default);

    /// <summary>Lista cuentas activas y su suscripción actual, con filtros operativos.</summary>
    Task<(IReadOnlyList<PlatformAccountDetail> Items, int Total)> ListAccountsAsync(string text, PlatformAccountStatus? status, int? expireInDays, int pageNumber, int size, DateTime nowUtc, CancellationToken cancellationToken = default);
}