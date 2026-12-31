using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using System.Diagnostics.CodeAnalysis;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Prepara el checkout de prueba con una reserva persistente previa a la llamada externa.</summary>
[SuppressMessage("SonarAnalyzer.CSharp", "S107", Justification = "Constructor receives cohesive authentication dependencies through dependency injection.")]
public sealed class CheckoutService(ICompanyRepository companyRepository, ISecurityRepository securityRepository, IUserRepository userRepository, IPaymentAttemptRepository paymentAttemptRepository, IVerifiedPaymentRepository verifiedPaymentRepository, IPaymentApplicationRepository paymentApplicationRepository, ICouponRepository couponRepository, IPlanQuoteService quotes, ISubscriptionOrderService orders, IOrderGateway gateway, CheckoutOptions options, TimeProvider clock) : ICheckoutService
{
    /// <summary>Reserva un intento por orden y prepara el checkout con el proveedor.</summary>
#pragma warning disable S3776
    public async Task<ApiResponse<DetailCheckout>> PrepareAsync(int companyId, Guid userPublicId, Guid orderId, CheckoutRequest request, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        var phone = request?.Phone?.Trim();
        if (orderId == Guid.Empty || string.IsNullOrWhiteSpace(phone) || phone.Length > 20
            || phone.Count(char.IsAsciiDigit) < 7 || phone.Skip(phone[0] == '+' ? 1 : 0).Any(c => !char.IsAsciiDigit(c)))
        {
            return ApiResponse<DetailCheckout>.Invalid("phone", AppResponseMessages.BusinessErrors.Validation076, AppResponseCodes.Messages.BusinessErrors.Validation076);
        }

        var account = await OwnAccountAsync(companyId, userPublicId, cancellationToken);
        if (account is null)
        {
            return ApiResponse<DetailCheckout>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden016, AppResponseCodes.Messages.BusinessErrors.Forbidden016);
        }

        var order = await paymentAttemptRepository.GetOrderAsync(account.Value, orderId, cancellationToken);
        if (order is null)
        {
            return ApiResponse<DetailCheckout>.NotFound(AppResponseMessages.BusinessErrors.NotFound018, AppResponseCodes.Messages.BusinessErrors.NotFound018);
        }

        if (order.CustomProposalId is not null && !CustomOrderValidator.Matches(order, userPublicId, clock.GetUtcNow().UtcDateTime))
        {
            return ApiResponse<DetailCheckout>.Conflict(AppResponseMessages.BusinessErrors.Conflict030, AppResponseCodes.Messages.BusinessErrors.Conflict030);
        }

        var couponReservation = await couponRepository.GetReservationAsync(account.Value, order.Id, cancellationToken);
        var terms = request.Terms;
        if (!request.AcceptsTerms || terms is null || !string.Equals(terms.PlanCode, order.PlanCode, StringComparison.Ordinal)
            || !string.Equals(terms.Cycle.ToString(), order.Cycle, StringComparison.Ordinal) || terms.Amount != order.Amount
            || terms.MaxCompanies != order.MaxCompanies || terms.MaxUsers != order.MaxUsers
            || terms.MaxMonthlyDocuments != order.MaxMonthlyDocuments || terms.AllowsApi != order.AllowsApi
            || !CouponConditionValidator.Matches(order, couponReservation, terms.Coupon))
        {
            return ApiResponse<DetailCheckout>.Conflict(AppResponseMessages.BusinessErrors.Conflict049, AppResponseCodes.Messages.BusinessErrors.Conflict049);
        }

        var existing = await paymentAttemptRepository.GetAsync(order.Id, cancellationToken);
        if (existing is not null)
        {
            if (existing.Method != PaymentAttemptMethod.Order || existing.AcceptedBy is null || existing.AcceptedAt is null)
            {
                return ApiResponse<DetailCheckout>.Conflict(AppResponseMessages.BusinessErrors.Conflict050, AppResponseCodes.Messages.BusinessErrors.Conflict050);
            }

            return ApiResponse<DetailCheckout>.Ok(Map(existing), AppResponseMessages.EndpointOperations.SubscriptionPrepareCheckout, AppResponseCodes.Messages.EndpointOperations.SubscriptionPrepareCheckout);
        }

        var minutes = options.ValidityMinutes;
        var now = clock.GetUtcNow().UtcDateTime;
        var expires = OrderExpiration(order, couponReservation, minutes);
        if (minutes <= 0 || expires is null || expires <= now || order.Amount <= 0)
        {
            return ApiResponse<DetailCheckout>.Conflict(AppResponseMessages.BusinessErrors.Conflict051, AppResponseCodes.Messages.BusinessErrors.Conflict051);
        }

        if (couponReservation is not null && (couponReservation.Status != CouponRedemptionStatus.Reserved || !couponReservation.Coupon.Active))
        {
            return ApiResponse<DetailCheckout>.Conflict(AppResponseMessages.BusinessErrors.Conflict034, AppResponseCodes.Messages.BusinessErrors.Conflict034);
        }

        if (!Enum.TryParse<BillingCycle>(order.Cycle, out var cycle) || !Enum.IsDefined(cycle))
        {
            return ApiResponse<DetailCheckout>.Conflict(AppResponseMessages.BusinessErrors.Conflict052, AppResponseCodes.Messages.BusinessErrors.Conflict052);
        }

        if (order.SourcePeriodId is not null)
        {
            if (order.ChangeAcceptedBy != userPublicId || order.ChangeAcceptedAt is null)
            {
                return ApiResponse<DetailCheckout>.Conflict(AppResponseMessages.BusinessErrors.Conflict035, AppResponseCodes.Messages.BusinessErrors.Conflict035);
            }

            var detail = new SubscriptionOrderDetail(order.PublicId, order.PlanCode, order.PlanName, cycle, order.Amount, order.CreatedAt, order.MaxCompanies, order.MaxUsers, order.MaxMonthlyDocuments, order.AllowsApi, order.ChangeOnFinish, order.ProposedStart, order.ProposedEnd, order.ProposedCredit, order.ProposedCost, order.QuoteExpiresAt, order.ProposedPeriodPrice, order.PromoDiscount, order.CustomProposalId is not null);
            var current = await orders.AcceptChangeAsync(companyId, userPublicId, orderId, new ChangeAcceptanceRequest(true, detail), cancellationToken);
            if (!current.Status)
            {
                return ApiResponse<DetailCheckout>.Conflict(current.Message, current.MessageCode);
            }
        }
        else if (order.CustomProposalId is null)
        {
            var quote = await quotes.QueryAsync(companyId, userPublicId, new PlanQuoteRequest(order.PlanCode, cycle), cancellationToken);
            if (!quote.Status || quote.Value.ReferentialAmount != order.Amount + (couponReservation?.Discount ?? 0))
            {
                return ApiResponse<DetailCheckout>.Conflict(AppResponseMessages.BusinessErrors.Conflict053, AppResponseCodes.Messages.BusinessErrors.Conflict053);
            }
        }

        if (!gateway.Available())
        {
            return ApiResponse<DetailCheckout>.Conflict(AppResponseMessages.BusinessErrors.Conflict054, AppResponseCodes.Messages.BusinessErrors.Conflict054);
        }

        var user = await userRepository.GetByPublicIdAsync(userPublicId, cancellationToken);
        if (user is null || !user.Active || string.IsNullOrWhiteSpace(user.Email))
        {
            return ApiResponse<DetailCheckout>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden017, AppResponseCodes.Messages.BusinessErrors.Forbidden017);
        }

        var attempt = new PaymentAttempt { SubscriptionOrderId = order.Id, Status = PaymentAttemptStatus.Preparing, ExpiresAt = expires.Value, AcceptedBy = userPublicId, AcceptedAt = now };
        var reservation = await paymentAttemptRepository.ReserveAsync(account.Value, attempt, cancellationToken);
        if (reservation == PaymentReservationResult.ExistsPendingOtherOrder)
        {
            return ApiResponse<DetailCheckout>.Conflict(AppResponseMessages.BusinessErrors.Conflict055, AppResponseCodes.Messages.BusinessErrors.Conflict055);
        }

        if (reservation == PaymentReservationResult.ExistsSameOrder)
        {
            var reserved = await paymentAttemptRepository.GetAsync(order.Id, cancellationToken);
            return reserved is null || reserved.Method != PaymentAttemptMethod.Order
                ? ApiResponse<DetailCheckout>.Conflict(AppResponseMessages.BusinessErrors.Conflict056, AppResponseCodes.Messages.BusinessErrors.Conflict056)
                : ApiResponse<DetailCheckout>.Ok(Map(reserved), AppResponseMessages.EndpointOperations.SubscriptionPrepareCheckout, AppResponseCodes.Messages.EndpointOperations.SubscriptionPrepareCheckout);
        }

        string preparedReference = null;
        try
        {
            var gatewayRequest = new GatewayOrderRequest(order.PublicId, order.Amount, user.Names, $"{user.PaternalSurname} {user.MaternalSurname}", user.Email, phone, attempt.ExpiresAt);
            var response = await gateway.CreateAsync(gatewayRequest, cancellationToken);
            var cents = checked((long)(order.Amount * 100));
#pragma warning disable S1192
            if (response is not null && response.Id?.StartsWith("ord_test_", StringComparison.Ordinal) == true && response.Cents == cents && response.Currency == "PEN" && response.Number == order.PublicId.ToString("N") && response.Status == "pending")
            {
                preparedReference = response.Id;
            }
#pragma warning restore S1192
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or InvalidOperationException or ArgumentException or OverflowException)
        {
            // No se reenvía: el proveedor pudo crear la orden aunque no se recibiera su respuesta.
            preparedReference = null;
        }

        // Registrar el resultado aunque el navegador se haya desconectado después de la llamada externa.
        attempt = await paymentAttemptRepository.FinishPreparationAsync(attempt.Id, preparedReference, CancellationToken.None);

        return ApiResponse<DetailCheckout>.Ok(Map(attempt), AppResponseMessages.EndpointOperations.SubscriptionPrepareCheckout, AppResponseCodes.Messages.EndpointOperations.SubscriptionPrepareCheckout);
    }

    /// <summary>Consulta el intento ya reservado para una orden de la cuenta.</summary>
    public async Task<ApiResponse<DetailCheckout>> GetAsync(int companyId, Guid userPublicId, Guid orderId, CancellationToken cancellationToken = default)
    {
        var account = await OwnAccountAsync(companyId, userPublicId, cancellationToken);
        if (account is null)
        {
            return ApiResponse<DetailCheckout>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden018, AppResponseCodes.Messages.BusinessErrors.Forbidden018);
        }

        var order = await paymentAttemptRepository.GetOrderAsync(account.Value, orderId, cancellationToken);
        var attempt = order is null ? null : await paymentAttemptRepository.GetAsync(order.Id, cancellationToken);

        if (attempt is null)
        {
            return ApiResponse<DetailCheckout>.NotFound(AppResponseMessages.BusinessErrors.NotFound021, AppResponseCodes.Messages.BusinessErrors.NotFound021);
        }

        if (attempt.Method != PaymentAttemptMethod.Order || attempt.AcceptedBy is null || attempt.AcceptedAt is null)
        {
            return ApiResponse<DetailCheckout>.Conflict(AppResponseMessages.BusinessErrors.Conflict050, AppResponseCodes.Messages.BusinessErrors.Conflict050);
        }

        return ApiResponse<DetailCheckout>.Ok(Map(attempt), AppResponseMessages.EndpointOperations.SubscriptionGetCheckout, AppResponseCodes.Messages.EndpointOperations.SubscriptionGetCheckout);
    }

    /// <summary>Consulta directamente al proveedor y aplica el pago si la transición desde prueba es válida.</summary>
    public async Task<ApiResponse<PaymentVerificationDetail>> VerifyPaymentAsync(int companyId, Guid userPublicId, Guid orderId, CancellationToken cancellationToken = default)
    {
        var account = await OwnAccountAsync(companyId, userPublicId, cancellationToken);
        if (account is null)
        {
            return ApiResponse<PaymentVerificationDetail>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden019, AppResponseCodes.Messages.BusinessErrors.Forbidden019);
        }

        var order = await paymentAttemptRepository.GetOrderAsync(account.Value, orderId, cancellationToken);
        var attempt = order is null ? null : await paymentAttemptRepository.GetAsync(order.Id, cancellationToken);
        return (await VerifyAttemptAsync(account.Value, order, attempt, cancellationToken)).WithSuccessMessage(AppResponseMessages.EndpointOperations.SubscriptionVerifyPayment, AppResponseCodes.Messages.EndpointOperations.SubscriptionVerifyPayment);
    }

    /// <summary>Procesa internamente una referencia obtenida de un evento consultado a la pasarela.</summary>
    public async Task<ApiResponse<PaymentVerificationDetail>> VerifyProviderReferenceAsync(string reference, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(reference) || !reference.StartsWith("ord_test_", StringComparison.Ordinal) || reference.Length > 100 || reference.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_'))
        {
            return ApiResponse<PaymentVerificationDetail>.Invalid("reference", AppResponseMessages.BusinessErrors.Validation077, AppResponseCodes.Messages.BusinessErrors.Validation077);
        }

        var attempt = await paymentAttemptRepository.GetByReferenceAsync(reference, cancellationToken);
        if (attempt?.Order is null)
        {
            return ApiResponse<PaymentVerificationDetail>.NotFound(AppResponseMessages.BusinessErrors.NotFound022, AppResponseCodes.Messages.BusinessErrors.NotFound022);
        }

        return await VerifyAttemptAsync(attempt.Order.AccountId, attempt.Order, attempt, cancellationToken);
    }

    /// <summary>Reconcilia internamente una orden consultada al proveedor, sin crear otra orden.</summary>
    public async Task<ApiResponse<bool>> ProcessQueriedOrderAsync(GatewayOrder providerOrder, CancellationToken cancellationToken = default)
    {
        if (providerOrder is null || string.IsNullOrWhiteSpace(providerOrder.Id) || !providerOrder.Id.StartsWith("ord_test_", StringComparison.Ordinal)
            || providerOrder.Id.Length > 100 || providerOrder.Id.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_')
            || !Guid.TryParseExact(providerOrder.Number, "N", out var orderId) || providerOrder.Currency != "PEN"
            || providerOrder.Status is not ("pending" or "paid"))
        {
            return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict057, AppResponseCodes.Messages.BusinessErrors.Conflict057);
        }

        var attempt = await paymentAttemptRepository.GetByPublicOrderAsync(orderId, cancellationToken);
        if (attempt?.Order is null || attempt.Method != PaymentAttemptMethod.Order || providerOrder.Number != attempt.Order.PublicId.ToString("N") || providerOrder.Cents != checked((long)(attempt.Order.Amount * 100)))
        {
            return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict058, AppResponseCodes.Messages.BusinessErrors.Conflict058);
        }

        if (attempt.Status is PaymentAttemptStatus.UnknownResult or PaymentAttemptStatus.Preparing && attempt.ProviderReference is null)
        {
            if (!await paymentAttemptRepository.LinkReconciledReferenceAsync(attempt.Id, providerOrder.Id, cancellationToken))
            {
                return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict059, AppResponseCodes.Messages.BusinessErrors.Conflict059);
            }
        }
        else if (attempt.Status != PaymentAttemptStatus.Prepared || attempt.ProviderReference != providerOrder.Id)
        {
            return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict060, AppResponseCodes.Messages.BusinessErrors.Conflict060);
        }

        if (providerOrder.Status == "pending")
        {
            return ApiResponse<bool>.Ok(false);
        }

        var payment = await VerifyProviderReferenceAsync(providerOrder.Id, cancellationToken);
        return payment.Status ? ApiResponse<bool>.Ok(true) : ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict061, AppResponseCodes.Messages.BusinessErrors.Conflict061);
    }

    private async Task<ApiResponse<PaymentVerificationDetail>> VerifyAttemptAsync(int accountId, SubscriptionOrder order, PaymentAttempt attempt, CancellationToken cancellationToken)
    {
        if (attempt is null || attempt.Method != PaymentAttemptMethod.Order || attempt.Status != PaymentAttemptStatus.Prepared || string.IsNullOrWhiteSpace(attempt.ProviderReference))
        {
            return ApiResponse<PaymentVerificationDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict062, AppResponseCodes.Messages.BusinessErrors.Conflict062);
        }

        var previous = await verifiedPaymentRepository.GetAsync(attempt.Id, cancellationToken);
        if (previous is not null)
        {
            return ApiResponse<PaymentVerificationDetail>.Ok(await ApplyYMapAsync(accountId, previous, cancellationToken));
        }

        if (!gateway.Available())
        {
            return ApiResponse<PaymentVerificationDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict063, AppResponseCodes.Messages.BusinessErrors.Conflict063);
        }

        GatewayOrder response;
        try
        {
            response = await gateway.QueryAsync(attempt.ProviderReference, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or InvalidOperationException or ArgumentException)
        {
            return ApiResponse<PaymentVerificationDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict064, AppResponseCodes.Messages.BusinessErrors.Conflict064);
        }

        var cents = checked((long)(order.Amount * 100));
        if (response is null || response.Id != attempt.ProviderReference || response.Number != order.PublicId.ToString("N") || response.Cents != cents || response.Currency != "PEN")
        {
            return ApiResponse<PaymentVerificationDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict065, AppResponseCodes.Messages.BusinessErrors.Conflict065);
        }

        if (response.Status != "paid")
        {
            return ApiResponse<PaymentVerificationDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict066, AppResponseCodes.Messages.BusinessErrors.Conflict066);
        }

        var payment = new VerifiedPayment { PaymentAttemptId = attempt.Id, ProviderReference = response.Id, Amount = order.Amount, Currency = response.Currency, VerifiedAt = clock.GetUtcNow().UtcDateTime };
        var registered = await verifiedPaymentRepository.RegisterAsync(payment, cancellationToken);

        return ApiResponse<PaymentVerificationDetail>.Ok(await ApplyYMapAsync(accountId, registered, cancellationToken));
    }

    /// <summary>Consulta al proveedor una referencia de pago ambigua antes de vincularla.</summary>
#pragma warning disable S3776
    public async Task<ApiResponse<PaymentVerificationDetail>> ReconcileAsync(int companyId, Guid userPublicId, Guid orderId, PaymentReconciliationRequest request, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        var reference = request?.ProviderReference?.Trim();
        if (string.IsNullOrWhiteSpace(reference) || reference.Length > 100 || !reference.StartsWith("ord_test_", StringComparison.Ordinal) || reference.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_'))
        {
            return ApiResponse<PaymentVerificationDetail>.Invalid("providerReference", AppResponseMessages.BusinessErrors.Validation078, AppResponseCodes.Messages.BusinessErrors.Validation078);
        }

        var account = await OwnAccountAsync(companyId, userPublicId, cancellationToken);
        if (account is null)
        {
            return ApiResponse<PaymentVerificationDetail>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden020, AppResponseCodes.Messages.BusinessErrors.Forbidden020);
        }

        var order = await paymentAttemptRepository.GetOrderAsync(account.Value, orderId, cancellationToken);
        var attempt = order is null ? null : await paymentAttemptRepository.GetAsync(order.Id, cancellationToken);
        if (attempt is null)
        {
            return ApiResponse<PaymentVerificationDetail>.NotFound(AppResponseMessages.BusinessErrors.NotFound021, AppResponseCodes.Messages.BusinessErrors.NotFound021);
        }

        if (attempt.Method != PaymentAttemptMethod.Order)
        {
            return ApiResponse<PaymentVerificationDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict067, AppResponseCodes.Messages.BusinessErrors.Conflict067);
        }

        if (attempt.Status == PaymentAttemptStatus.Prepared && attempt.ProviderReference == reference)
        {
            return (await VerifyPaymentAsync(companyId, userPublicId, orderId, cancellationToken)).WithSuccessMessage(AppResponseMessages.EndpointOperations.SubscriptionReconcilePayment, AppResponseCodes.Messages.EndpointOperations.SubscriptionReconcilePayment);
        }

        if (attempt.Status != PaymentAttemptStatus.UnknownResult || attempt.ProviderReference is not null || !gateway.Available())
        {
            return ApiResponse<PaymentVerificationDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict068, AppResponseCodes.Messages.BusinessErrors.Conflict068);
        }

        GatewayOrder response;
        try
        {
            response = await gateway.QueryAsync(reference, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or InvalidOperationException or ArgumentException)
        {
            return ApiResponse<PaymentVerificationDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict069, AppResponseCodes.Messages.BusinessErrors.Conflict069);
        }

        if (response is null || response.Id != reference || response.Number != order.PublicId.ToString("N") || response.Cents != checked((long)(order.Amount * 100)) || response.Currency != "PEN" || response.Status != "paid")
        {
            return ApiResponse<PaymentVerificationDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict070, AppResponseCodes.Messages.BusinessErrors.Conflict070);
        }

        if (!await paymentAttemptRepository.LinkReconciledReferenceAsync(attempt.Id, reference, cancellationToken))
        {
            return ApiResponse<PaymentVerificationDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict071, AppResponseCodes.Messages.BusinessErrors.Conflict071);
        }

        return (await VerifyPaymentAsync(companyId, userPublicId, orderId, cancellationToken)).WithSuccessMessage(AppResponseMessages.EndpointOperations.SubscriptionReconcilePayment, AppResponseCodes.Messages.EndpointOperations.SubscriptionReconcilePayment);
    }

    private async Task<int?> OwnAccountAsync(int companyId, Guid userPublicId, CancellationToken cancellationToken)
    {
        if (!await companyRepository.IsOwnerAsync(companyId, userPublicId, cancellationToken))
        {
            return null;
        }

        return await securityRepository.CompanyAccountAsync(companyId, cancellationToken);
    }

    private DetailCheckout Map(PaymentAttempt attempt)
    {
        var publicKey = attempt.Status == PaymentAttemptStatus.Prepared ? gateway.PublicKey() : null;

        return new DetailCheckout(attempt.PublicId, attempt.Status, attempt.ProviderReference, publicKey, attempt.ExpiresAt);
    }

    private async Task<PaymentVerificationDetail> ApplyYMapAsync(int accountId, VerifiedPayment payment, CancellationToken cancellationToken)
    {
        var period = await paymentApplicationRepository.ApplyFromTestAsync(accountId, payment.Id, clock.GetUtcNow().UtcDateTime, cancellationToken)
            ?? await paymentApplicationRepository.ApplyChangeAsync(accountId, payment.Id, clock.GetUtcNow().UtcDateTime, cancellationToken);

        return new PaymentVerificationDetail(payment.PublicId, payment.Amount, payment.Currency, payment.VerifiedAt, period is null, period?.Start, period?.End, payment.RequiredReview, payment.ReturnedCents / 100m, payment.DisputeDetected, payment.ReversalDetected);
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