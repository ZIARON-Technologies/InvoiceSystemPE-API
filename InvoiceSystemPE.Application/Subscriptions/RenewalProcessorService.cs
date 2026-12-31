using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Evalúa un lote acotado de renovaciones para el entorno de prueba.</summary>
public sealed class RenewalProcessorService(IRenewalReservationRepository renewalReservationRepository, IRenewalSubmissionService submissions, IRecurringChargeGateway gateway, PaymentCardOptions cards, AutomaticRenewalOptions options, TimeProvider clock) : IRenewalProcessorService
{
    /// <summary>Recorre candidatos con cursor y no reenvía intentos tomados o ambiguos.</summary>
#pragma warning disable S3776
    public async Task<RenewalBatchResult> ProcessBatchAsync(long cursor, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (!options.Enabled || !cards.PublishedRenewal() || !gateway.Available() || options.AdvanceHours is < 1 or > 744 || options.BatchSize is < 1 or > 100)
        {
            return new RenewalBatchResult(0, 0, 0, 0, 0);
        }

        var now = clock.GetUtcNow().UtcDateTime;
        var advance = TimeSpan.FromHours(options.AdvanceHours);
        var candidates = await renewalReservationRepository.ListCandidatesAsync(cursor, options.BatchSize, cards.RenewalTermsVersion, now, advance, cancellationToken);
        var verified = 0;
        var pendingItems = 0;
        var errors = 0;
        var cursorLast = cursor;
        foreach (var candidate in candidates)
        {
            cancellationToken.ThrowIfCancellationRequested();
            cursorLast = candidate.Cursor;
            try
            {
                var reservation = await renewalReservationRepository.ReserveAsync(candidate.AuthorizationId, cards.RenewalTermsVersion, clock.GetUtcNow().UtcDateTime, advance, cancellationToken);
                if (reservation is null)
                {
                    pendingItems++;
                    continue;
                }

                if (reservation.Amount == 0)
                {
                    var period = await renewalReservationRepository.ApplyFreeAsync(reservation.PublicId, cards.RenewalTermsVersion, clock.GetUtcNow().UtcDateTime, cancellationToken);
                    if (period is null)
                    {
                        pendingItems++;
                    }
                    else
                    {
                        verified++;
                    }

                    continue;
                }

                var (attempt, _) = await renewalReservationRepository.PrepareAttemptAsync(reservation.PublicId, cards.RenewalTermsVersion, clock.GetUtcNow().UtcDateTime, cancellationToken);
                if (attempt is null)
                {
                    pendingItems++;
                    continue;
                }

                var sent = await submissions.SendAsync(reservation.PublicId, cancellationToken);
                if (sent.Status && sent.Value)
                {
                    verified++;
                }
                else
                {
                    pendingItems++;
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception)
            {
                // Se cuentan errores sin registrar datos personales o referencias del proveedor.
                errors++;
                // Tras un error de persistencia, el contexto puede conservar cambios sin guardar.
                break;
            }
        }

        return new RenewalBatchResult(candidates.Count == 0 ? 0 : cursorLast, verified + pendingItems + errors, verified, pendingItems, errors);
    }
}