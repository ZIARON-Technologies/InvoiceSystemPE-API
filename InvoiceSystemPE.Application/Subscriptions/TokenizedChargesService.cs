using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using System.Diagnostics.CodeAnalysis;
using InvoiceSystemPE.Domain.Models;
using InvoiceSystemPE.Domain.Exceptions;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Gestiona cargos de prueba con reserva previa y verificación directa al proveedor.</summary>
[SuppressMessage("SonarAnalyzer.CSharp", "S107", Justification = "Constructor receives cohesive authentication dependencies through dependency injection.")]
public sealed class TokenizedChargesService(ICompanyRepository companyRepository, ISecurityRepository securityRepository, IUserRepository userRepository, IPaymentAttemptRepository paymentAttemptRepository, IVerifiedPaymentRepository verifiedPaymentRepository, IPaymentApplicationRepository paymentApplicationRepository, ICouponRepository couponRepository, IPlanQuoteService quotes, ISubscriptionOrderService orders, IChargeGateway gateway, CheckoutOptions options, TimeProvider clock) : ITokenizedChargesService
{
    /// <summary>Reserva el intento antes de enviar el token temporal, sin reenvíos automáticos.</summary>
#pragma warning disable S3776
    public async Task<ApiResponse<TokenizedChargeDetail>> CreateAsync(int companyId, Guid userPublicId, Guid orderId, TokenizedChargeRequest request, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        var token = request?.Token?.Trim();
        if (orderId == Guid.Empty || string.IsNullOrWhiteSpace(token) || token.Length > 100 || !(token.StartsWith("tkn_test_", StringComparison.Ordinal) || token.StartsWith("ype_test_", StringComparison.Ordinal)) || token.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_'))
        {
            return ApiResponse<TokenizedChargeDetail>.Invalid("token", AppResponseMessages.BusinessErrors.Validation073, AppResponseCodes.Messages.BusinessErrors.Validation073);
        }

        var device = string.IsNullOrWhiteSpace(request.DeviceId) ? null : request.DeviceId.Trim();
        if (device is not null && (device.Length > 100 || device.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-')))
        {
            return ApiResponse<TokenizedChargeDetail>.Invalid("deviceId", AppResponseMessages.BusinessErrors.Validation074, AppResponseCodes.Messages.BusinessErrors.Validation074);
        }

        var account = await OwnAccountAsync(companyId, userPublicId, cancellationToken);
        if (account is null)
        {
            return ApiResponse<TokenizedChargeDetail>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden012, AppResponseCodes.Messages.BusinessErrors.Forbidden012);
        }

        var order = await paymentAttemptRepository.GetOrderAsync(account.Value, orderId, cancellationToken);
        if (order is null)
        {
            return ApiResponse<TokenizedChargeDetail>.NotFound(AppResponseMessages.BusinessErrors.NotFound018, AppResponseCodes.Messages.BusinessErrors.NotFound018);
        }

        if (order.CustomProposalId is not null && !CustomOrderValidator.Matches(order, userPublicId, clock.GetUtcNow().UtcDateTime))
        {
            return ApiResponse<TokenizedChargeDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict030, AppResponseCodes.Messages.BusinessErrors.Conflict030);
        }

        var couponReservation = await couponRepository.GetReservationAsync(account.Value, order.Id, cancellationToken);
        var terms = request.Terms;
        if (!request.AcceptsTerms || terms is null || !string.Equals(terms.PlanCode, order.PlanCode, StringComparison.Ordinal)
            || !string.Equals(terms.Cycle.ToString(), order.Cycle, StringComparison.Ordinal) || terms.Amount != order.Amount
            || terms.MaxCompanies != order.MaxCompanies || terms.MaxUsers != order.MaxUsers
            || terms.MaxMonthlyDocuments != order.MaxMonthlyDocuments || terms.AllowsApi != order.AllowsApi
            || !CouponConditionValidator.Matches(order, couponReservation, terms.Coupon))
        {
            return ApiResponse<TokenizedChargeDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict031, AppResponseCodes.Messages.BusinessErrors.Conflict031);
        }

        var existing = await paymentAttemptRepository.GetAsync(order.Id, cancellationToken);
        if (existing is not null)
        {
            if (existing.Method != PaymentAttemptMethod.TokenizedCharge)
            {
                return ApiResponse<TokenizedChargeDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict032, AppResponseCodes.Messages.BusinessErrors.Conflict032);
            }

            return (await QueryAttemptAsync(account.Value, order, existing, cancellationToken)).WithSuccessMessage(AppResponseMessages.EndpointOperations.SubscriptionCreateCharge, AppResponseCodes.Messages.EndpointOperations.SubscriptionCreateCharge);
        }

        var now = clock.GetUtcNow().UtcDateTime;
        var expires = OrderExpiration(order, couponReservation, options.ValidityMinutes);
        if (options.ValidityMinutes <= 0 || expires is null || expires <= now || order.Amount <= 0)
        {
            return ApiResponse<TokenizedChargeDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict033, AppResponseCodes.Messages.BusinessErrors.Conflict033);
        }

        if (couponReservation is not null && (couponReservation.Status != CouponRedemptionStatus.Reserved || !couponReservation.Coupon.Active))
        {
            return ApiResponse<TokenizedChargeDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict034, AppResponseCodes.Messages.BusinessErrors.Conflict034);
        }

        if (order.SourcePeriodId is not null)
        {
            if (order.ChangeAcceptedBy != userPublicId || order.ChangeAcceptedAt is null)
            {
                return ApiResponse<TokenizedChargeDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict035, AppResponseCodes.Messages.BusinessErrors.Conflict035);
            }

            var detail = new SubscriptionOrderDetail(order.PublicId, order.PlanCode, order.PlanName, terms.Cycle, order.Amount, order.CreatedAt, order.MaxCompanies, order.MaxUsers, order.MaxMonthlyDocuments, order.AllowsApi, order.ChangeOnFinish, order.ProposedStart, order.ProposedEnd, order.ProposedCredit, order.ProposedCost, order.QuoteExpiresAt, order.ProposedPeriodPrice, order.PromoDiscount, order.CustomProposalId is not null);
            var current = await orders.AcceptChangeAsync(companyId, userPublicId, orderId, new ChangeAcceptanceRequest(true, detail), cancellationToken);
            if (!current.Status)
            {
                return ApiResponse<TokenizedChargeDetail>.Conflict(current.Message, current.MessageCode);
            }
        }
        else if (order.CustomProposalId is null)
        {
            var quote = await quotes.QueryAsync(companyId, userPublicId, new PlanQuoteRequest(order.PlanCode, terms.Cycle), cancellationToken);
            if (!quote.Status || quote.Value.ReferentialAmount != order.Amount + (couponReservation?.Discount ?? 0))
            {
                return ApiResponse<TokenizedChargeDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict036, AppResponseCodes.Messages.BusinessErrors.Conflict036);
            }
        }

        if (!gateway.Available())
        {
            return ApiResponse<TokenizedChargeDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict037, AppResponseCodes.Messages.BusinessErrors.Conflict037);
        }

        var user = await userRepository.GetByPublicIdAsync(userPublicId, cancellationToken);
        if (user is not { Active: true } || string.IsNullOrWhiteSpace(user.Email))
        {
            return ApiResponse<TokenizedChargeDetail>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden013, AppResponseCodes.Messages.BusinessErrors.Forbidden013);
        }

        var attempt = new PaymentAttempt { SubscriptionOrderId = order.Id, Method = PaymentAttemptMethod.TokenizedCharge, Status = PaymentAttemptStatus.Preparing, ExpiresAt = expires.Value, AcceptedBy = userPublicId, AcceptedAt = now };
        var reservation = await paymentAttemptRepository.ReserveAsync(account.Value, attempt, cancellationToken);
        if (reservation == PaymentReservationResult.ExistsPendingOtherOrder)
        {
            return ApiResponse<TokenizedChargeDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict038, AppResponseCodes.Messages.BusinessErrors.Conflict038);
        }

        if (reservation == PaymentReservationResult.ExistsSameOrder)
        {
            return (await QueryAttemptAsync(account.Value, order, await paymentAttemptRepository.GetAsync(order.Id, cancellationToken), cancellationToken)).WithSuccessMessage(AppResponseMessages.EndpointOperations.SubscriptionCreateCharge, AppResponseCodes.Messages.EndpointOperations.SubscriptionCreateCharge);
        }

        string reference = null;
        try
        {
            var charge = await gateway.CreateAsync(new GatewayChargeRequest(order.PublicId, order.Amount, user.Email, token, device), cancellationToken);
            if (Matches(charge, order))
            {
                reference = charge.Id;
            }
        }
        catch (AuthenticationChallengeException) when (device is not null && gateway.AvailableAuthentication())
        {
            // Desafío confirmado por el contrato configurado: el cargo no se creó. Se guarda solo la huella del token y del
            // dispositivo para exigir los mismos datos en la única continuación permitida.
            if (await paymentAttemptRepository.MarkRequiresAuthenticationAsync(attempt.Id, AuthenticationFingerprint(attempt.PublicId, token, device), CancellationToken.None))
            {
                return (await QueryAttemptAsync(account.Value, order, await paymentAttemptRepository.GetAsync(order.Id, CancellationToken.None), CancellationToken.None)).WithSuccessMessage(AppResponseMessages.EndpointOperations.SubscriptionCreateCharge, AppResponseCodes.Messages.EndpointOperations.SubscriptionCreateCharge);
            }
        }
        catch (Exception ex) when (ex is AuthenticationChallengeException or HttpRequestException or OperationCanceledException or InvalidOperationException or ArgumentException or OverflowException)
        {
            // El proveedor pudo recibir el cargo; no se reenvía el token ni se registra en logs.
            reference = null;
        }

        attempt = await paymentAttemptRepository.FinishPreparationAsync(attempt.Id, reference, CancellationToken.None);
        return (await QueryAttemptAsync(account.Value, order, attempt, CancellationToken.None)).WithSuccessMessage(AppResponseMessages.EndpointOperations.SubscriptionCreateCharge, AppResponseCodes.Messages.EndpointOperations.SubscriptionCreateCharge);
    }

    /// <summary>
    /// Continúa, una sola vez, un cargo cuyo primer intento quedó en <c>RequiresAuthentication</c>, con los mismos token y
    /// dispositivo y el resultado de la autenticación 3DS. Deshabilitado mientras el contrato no esté configurado.
    /// </summary>
#pragma warning disable S3776 // Las comprobaciones se leen en orden: cada una evita un posible doble cobro.
    public async Task<ApiResponse<TokenizedChargeDetail>> ContinueAuthenticationAsync(int companyId, Guid userPublicId, Guid orderId, ChargeAuthenticationRequest request, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        var token = request?.Token?.Trim();
        var device = request?.DeviceId?.Trim();
        var authentication = request is null ? null : new Culqi3DsAuthenticationData(request.Eci?.Trim(), request.Xid?.Trim(), request.Cavv?.Trim(), request.ProtocolVersion?.Trim(), request.IdDirectoryServerTransaction?.Trim());
        if (orderId == Guid.Empty || string.IsNullOrWhiteSpace(token) || token.Length > 100 || token.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_')
            || string.IsNullOrWhiteSpace(device) || device.Length > 100 || device.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-') || authentication?.ValidFormat() != true)
        {
            return ApiResponse<TokenizedChargeDetail>.Invalid("authentication", AppResponseMessages.BusinessErrors.Validation075, AppResponseCodes.Messages.BusinessErrors.Validation075);
        }

        if (!gateway.AvailableAuthentication())
        {
            return ApiResponse<TokenizedChargeDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict039, AppResponseCodes.Messages.BusinessErrors.Conflict039);
        }

        var account = await OwnAccountAsync(companyId, userPublicId, cancellationToken);
        if (account is null)
        {
            return ApiResponse<TokenizedChargeDetail>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden014, AppResponseCodes.Messages.BusinessErrors.Forbidden014);
        }

        var order = await paymentAttemptRepository.GetOrderAsync(account.Value, orderId, cancellationToken);
        var attempt = order is null ? null : await paymentAttemptRepository.GetAsync(order.Id, cancellationToken);
        if (attempt is null || attempt.Method != PaymentAttemptMethod.TokenizedCharge || attempt.AcceptedBy != userPublicId)
        {
            return ApiResponse<TokenizedChargeDetail>.NotFound(AppResponseMessages.BusinessErrors.NotFound019, AppResponseCodes.Messages.BusinessErrors.NotFound019);
        }

        if (attempt.Status != PaymentAttemptStatus.RequiresAuthentication)
        {
            // Ya se continuó (o nunca hubo desafío): se informa el estado sin volver a cobrar.
            return (await QueryAttemptAsync(account.Value, order, attempt, cancellationToken)).WithSuccessMessage(AppResponseMessages.EndpointOperations.SubscriptionContinueCharge, AppResponseCodes.Messages.EndpointOperations.SubscriptionContinueCharge);
        }

        if (attempt.ExpiresAt <= clock.GetUtcNow().UtcDateTime)
        {
            return ApiResponse<TokenizedChargeDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict033, AppResponseCodes.Messages.BusinessErrors.Conflict033);
        }

        var user = await userRepository.GetByPublicIdAsync(userPublicId, cancellationToken);
        if (user is not { Active: true } || string.IsNullOrWhiteSpace(user.Email))
        {
            return ApiResponse<TokenizedChargeDetail>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden013, AppResponseCodes.Messages.BusinessErrors.Forbidden013);
        }

        // La huella exige el mismo token y dispositivo; la toma es atómica, así que solo una solicitud continúa.
        if (!await paymentAttemptRepository.TakeAuthenticationContinuationAsync(account.Value, companyId, userPublicId, attempt.Id, AuthenticationFingerprint(attempt.PublicId, token, device), cancellationToken))
        {
            return ApiResponse<TokenizedChargeDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict040, AppResponseCodes.Messages.BusinessErrors.Conflict040);
        }

        string reference = null;
        try
        {
            var charge = await gateway.ContinueAsync(new GatewayChargeRequest(order.PublicId, order.Amount, user.Email, token, device), authentication, cancellationToken);
            if (Matches(charge, order))
            {
                reference = charge.Id;
            }
        }
        catch (Exception ex) when (ex is AuthenticationChallengeException or HttpRequestException or OperationCanceledException or InvalidOperationException or ArgumentException or OverflowException)
        {
            // Respuesta perdida, rechazo o nuevo desafío: el intento queda incierto y no se repite.
            reference = null;
        }

        attempt = await paymentAttemptRepository.FinishPreparationAsync(attempt.Id, reference, CancellationToken.None);
        return (await QueryAttemptAsync(account.Value, order, attempt, CancellationToken.None)).WithSuccessMessage(AppResponseMessages.EndpointOperations.SubscriptionContinueCharge, AppResponseCodes.Messages.EndpointOperations.SubscriptionContinueCharge);
    }

    /// <summary>
    /// Consulta el estado de un cobro con tarjeta de una orden de la cuenta.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="userPublicId">Identificador público del usuario.</param>
    /// <param name="orderId">Identificador público de la orden.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El estado del cobro.</returns>
    public async Task<ApiResponse<TokenizedChargeDetail>> QueryAsync(int companyId, Guid userPublicId, Guid orderId, CancellationToken cancellationToken = default)
    {
        var account = await OwnAccountAsync(companyId, userPublicId, cancellationToken);
        if (account is null)
        {
            return ApiResponse<TokenizedChargeDetail>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden015, AppResponseCodes.Messages.BusinessErrors.Forbidden015);
        }

        var order = await paymentAttemptRepository.GetOrderAsync(account.Value, orderId, cancellationToken);
        var attempt = order is null ? null : await paymentAttemptRepository.GetAsync(order.Id, cancellationToken);
        return attempt is null ? ApiResponse<TokenizedChargeDetail>.NotFound(AppResponseMessages.BusinessErrors.NotFound020, AppResponseCodes.Messages.BusinessErrors.NotFound020) : (await QueryAttemptAsync(account.Value, order, attempt, cancellationToken)).WithSuccessMessage(AppResponseMessages.EndpointOperations.SubscriptionQueryCharge, AppResponseCodes.Messages.EndpointOperations.SubscriptionQueryCharge);
    }

    /// <summary>Reconcilia internamente un cargo consultado al proveedor tras recibir un evento.</summary>
    public async Task<ApiResponse<bool>> ProcessQueriedChargeAsync(GatewayCharge charge, CancellationToken cancellationToken = default)
    {
        if (charge is null || string.IsNullOrWhiteSpace(charge.Id) || !charge.Id.StartsWith("chr_test_", StringComparison.Ordinal) || charge.Id.Length > 100
            || charge.Id.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_') || charge.OrderId == Guid.Empty || !charge.Captured || !charge.Paid
            || charge.InDispute || charge.ReturnedCents != 0 || charge.CurrentCents != charge.Cents)
        {
            return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict041, AppResponseCodes.Messages.BusinessErrors.Conflict041);
        }

        var attempt = await paymentAttemptRepository.GetByPublicOrderAsync(charge.OrderId, cancellationToken);
        if (attempt?.Order is null || attempt.Method is not (PaymentAttemptMethod.TokenizedCharge or PaymentAttemptMethod.RecurringCharge) || !Matches(charge, attempt.Order))
        {
            return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict042, AppResponseCodes.Messages.BusinessErrors.Conflict042);
        }

        if (attempt.Status is PaymentAttemptStatus.Preparing or PaymentAttemptStatus.UnknownResult && attempt.ProviderReference is null)
        {
            if (!await paymentAttemptRepository.LinkReconciledReferenceAsync(attempt.Id, charge.Id, cancellationToken))
            {
                return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict043, AppResponseCodes.Messages.BusinessErrors.Conflict043);
            }
        }
        else if (attempt.Status != PaymentAttemptStatus.Prepared || attempt.ProviderReference != charge.Id)
        {
            return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict044, AppResponseCodes.Messages.BusinessErrors.Conflict044);
        }

        var result = await QueryAttemptAsync(attempt.Order.AccountId, attempt.Order, attempt, cancellationToken);
        return result.Status && result.Value.Payment is not null ? ApiResponse<bool>.Ok(true) : ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict045, AppResponseCodes.Messages.BusinessErrors.Conflict045);
    }

    /// <summary>Registra una devolución, disputa o reversión verificada directamente con la pasarela.</summary>
    public async Task<ApiResponse<bool>> ProcessIncidentAsync(GatewayCharge charge, CancellationToken cancellationToken = default)
    {
        if (charge is null || string.IsNullOrWhiteSpace(charge.Id) || !charge.Id.StartsWith("chr_test_", StringComparison.Ordinal) || charge.Id.Length > 100 || charge.Id.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_'))
        {
            return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict046, AppResponseCodes.Messages.BusinessErrors.Conflict046);
        }

        var registered = await paymentApplicationRepository.RegisterIncidentAsync(charge, clock.GetUtcNow().UtcDateTime, cancellationToken);
        return registered ? ApiResponse<bool>.Ok(true) : ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict047, AppResponseCodes.Messages.BusinessErrors.Conflict047);
    }

    private async Task<ApiResponse<TokenizedChargeDetail>> QueryAttemptAsync(int accountId, SubscriptionOrder order, PaymentAttempt attempt, CancellationToken cancellationToken)
    {
        if (attempt is null || attempt.Method is not (PaymentAttemptMethod.TokenizedCharge or PaymentAttemptMethod.RecurringCharge) || attempt.AcceptedBy is null || attempt.AcceptedAt is null)
        {
            return ApiResponse<TokenizedChargeDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict048, AppResponseCodes.Messages.BusinessErrors.Conflict048);
        }

        var payment = await verifiedPaymentRepository.GetAsync(attempt.Id, cancellationToken);
        if (payment is null && attempt.Status == PaymentAttemptStatus.Prepared && attempt.ProviderReference is not null && gateway.Available())
        {
            GatewayCharge charge;
            try
            {
                charge = await gateway.QueryAsync(attempt.ProviderReference, cancellationToken);
            }
            catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or InvalidOperationException or ArgumentException)
            {
                return ApiResponse<TokenizedChargeDetail>.Ok(new TokenizedChargeDetail(attempt.PublicId, attempt.Status, null));
            }

            if (Matches(charge, order) && charge.Id == attempt.ProviderReference && charge.Captured && charge.Paid && !charge.InDispute && charge.ReturnedCents == 0 && charge.CurrentCents == charge.Cents)
            {
                payment = await verifiedPaymentRepository.RegisterAsync(new VerifiedPayment { PaymentAttemptId = attempt.Id, ProviderReference = charge.Id, Amount = order.Amount, Currency = charge.Currency, VerifiedAt = clock.GetUtcNow().UtcDateTime }, cancellationToken);
            }
        }

        PaymentVerificationDetail detail = null;
        if (payment is not null)
        {
            var period = await paymentApplicationRepository.ApplyFromTestAsync(accountId, payment.Id, clock.GetUtcNow().UtcDateTime, cancellationToken)
                ?? await paymentApplicationRepository.ApplyChangeAsync(accountId, payment.Id, clock.GetUtcNow().UtcDateTime, cancellationToken);
            detail = new PaymentVerificationDetail(payment.PublicId, payment.Amount, payment.Currency, payment.VerifiedAt, period is null, period?.Start, period?.End, payment.RequiredReview, payment.ReturnedCents / 100m, payment.DisputeDetected, payment.ReversalDetected);
        }

        return ApiResponse<TokenizedChargeDetail>.Ok(new TokenizedChargeDetail(attempt.PublicId, attempt.Status, detail));
    }

    private async Task<int?> OwnAccountAsync(int companyId, Guid userPublicId, CancellationToken cancellationToken)
    {
        return await companyRepository.IsOwnerAsync(companyId, userPublicId, cancellationToken) ? await securityRepository.CompanyAccountAsync(companyId, cancellationToken) : null;
    }

    /// <summary>
    /// Huella SHA-256 (hex) del token temporal y del dispositivo; permite exigir los mismos datos sin guardar el token.
    /// </summary>
    /// <param name="attempt">Identificador público del intento (la huella no se repite entre intentos).</param>
    /// <param name="token">Token temporal.</param>
    /// <param name="device">Identificador del dispositivo.</param>
    /// <returns>64 caracteres hexadecimales.</returns>
    private static string AuthenticationFingerprint(Guid attempt, string token, string device)
    {
        return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(attempt.ToString("N") + "\n" + token + "\n" + device)));
    }

    private static bool Matches(GatewayCharge charge, SubscriptionOrder order)
    {
        return charge is not null && charge.Id?.StartsWith("chr_test_", StringComparison.Ordinal) == true && charge.Id.Length <= 100
            && charge.Id.All(c => char.IsAsciiLetterOrDigit(c) || c == '_') && charge.OrderId == order.PublicId && charge.Cents == checked((long)(order.Amount * 100)) && charge.Currency == "PEN";
    }

    /// <summary>
    /// Hasta cuándo se puede pagar la orden: la reserva del cupón, la cotización (cambio de plan) o, si no, los minutos
    /// de vigencia desde que se creó.
    /// </summary>
    /// <param name="order">Orden de contratación.</param>
    /// <param name="couponReservation">Reserva del cupón aplicado (puede ser null).</param>
    /// <param name="validityMinutes">Minutos de vigencia de una orden nueva.</param>
    /// <returns>La fecha UTC de vencimiento, o null si no tiene.</returns>
    private static DateTime? OrderExpiration(SubscriptionOrder order, CouponRedemption couponReservation, int validityMinutes)
    {
        if (couponReservation is not null)
        {
            return couponReservation.ReservationExpiresAt;
        }

        if (order.SourcePeriodId is null)
        {
            var expiration = order.CreatedAt.AddMinutes(validityMinutes);
            return order.CustomProposal is { } proposal && proposal.ExpiresAt < expiration ? proposal.ExpiresAt : expiration;
        }

        return order.QuoteExpiresAt;
    }
}