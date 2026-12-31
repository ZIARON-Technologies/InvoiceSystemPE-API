using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Envía un único intento recurrente de prueba y verifica el cargo con el proveedor.</summary>
public sealed class RenewalSubmissionService(IRenewalReservationRepository renewalReservationRepository, IPaymentAttemptRepository paymentAttemptRepository, ICardReferenceProtector protector, IRecurringChargeGateway gateway, ITokenizedChargesService charges, PaymentCardOptions options, TimeProvider clock) : IRenewalSubmissionService
{
    /// <summary>Intenta enviar una reserva una sola vez; falso indica que no quedó un pago verificado.</summary>
    public async Task<ApiResponse<bool>> SendAsync(Guid reservationId, CancellationToken cancellationToken = default)
    {
        if (reservationId == Guid.Empty)
        {
            return ApiResponse<bool>.Invalid("reservation", AppResponseMessages.BusinessErrors.Validation096, AppResponseCodes.Messages.BusinessErrors.Validation096);
        }

        if (!options.PublishedRenewal() || !gateway.Available())
        {
            return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict104, AppResponseCodes.Messages.BusinessErrors.Conflict104);
        }

        var submission = await renewalReservationRepository.TakeForSubmissionAsync(reservationId, options.RenewalTermsVersion, clock.GetUtcNow().UtcDateTime, cancellationToken);
        if (submission is null)
        {
            return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict105, AppResponseCodes.Messages.BusinessErrors.Conflict105);
        }

        GatewayCharge charge = null;
        try
        {
            var card = protector.Unprotect(submission.AccountId, submission.CardId, false, submission.ProtectedCard);
            var response = await gateway.CreateAsync(new GatewayRecurringChargeRequest(submission.OrderId, submission.Amount, submission.Email, card), cancellationToken);
            if (response is not null && response.Id?.StartsWith("chr_test_", StringComparison.Ordinal) == true && response.Id.Length <= 100
                && response.Id.All(c => char.IsAsciiLetterOrDigit(c) || c == '_') && response.OrderId == submission.OrderId
                && response.Currency == "PEN" && response.Cents == checked((long)(submission.Amount * 100)))
            {
                charge = response;
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or InvalidOperationException or ArgumentException or OverflowException or System.Security.Cryptography.CryptographicException)
        {
            // Una respuesta ausente puede corresponder a un cargo recibido: no se vuelve a enviar.
        }

        var attempt = await paymentAttemptRepository.FinishPreparationAsync(submission.AttemptId, charge?.Id, CancellationToken.None);
        if (charge is null || attempt.ProviderReference != charge.Id || !charge.Captured || !charge.Paid || charge.InDispute || charge.ReturnedCents != 0 || charge.CurrentCents != charge.Cents)
        {
            return ApiResponse<bool>.Ok(false);
        }

        var verified = await charges.ProcessQueriedChargeAsync(charge, CancellationToken.None);
        return ApiResponse<bool>.Ok(verified.Status && verified.Value);
    }
}