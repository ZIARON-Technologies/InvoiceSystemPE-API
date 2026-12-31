using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Reserva un cálculo de renovación una sola vez por período.</summary>
public interface IRenewalReservationRepository
{
    /// <summary>Lista candidatos con paginación por cursor sin incluir intentos ya tomados.</summary>
    Task<IReadOnlyList<RenewalCandidate>> ListCandidatesAsync(long afterOf, int size, string termsVersion, DateTime nowUtc, TimeSpan advance, CancellationToken cancellationToken = default);

    /// <summary>Reserva el cálculo validando autorización, tarjeta, plan y límite bajo el bloqueo de cuenta.</summary>
    Task<RenewalReservation> ReserveAsync(Guid authorizationId, string termsVersion, DateTime nowUtc, TimeSpan advance, CancellationToken cancellationToken = default);

    /// <summary>Prepara una única orden e intento tras volver a validar las condiciones vigentes.</summary>
    Task<(PaymentAttempt Attempt, bool Created)> PrepareAttemptAsync(Guid reservationId, string termsVersion, DateTime nowUtc, CancellationToken cancellationToken = default);

    /// <summary>Toma el intento una sola vez para envío tras comprobar nuevamente la autorización.</summary>
    Task<ReservedRenewalSubmission> TakeForSubmissionAsync(Guid reservationId, string termsVersion, DateTime nowUtc, CancellationToken cancellationToken = default);

    /// <summary>Aplica una renovación cubierta al cien por ciento sin crear un intento ni un pago.</summary>
    Task<SubscriptionPeriod> ApplyFreeAsync(Guid reservationId, string termsVersion, DateTime nowUtc, CancellationToken cancellationToken = default);
}