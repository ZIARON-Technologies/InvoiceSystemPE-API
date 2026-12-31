using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>
/// Prepara sesiones de prueba de Izipay para órdenes iniciales, con cupón, cambios de plan aceptados y propuestas
/// personalizadas, con las mismas comprobaciones del checkout. No acredita pagos: eso solo ocurre al procesar una
/// notificación firmada (<see cref="IzipayNotificationProcessor"/>).
/// </summary>
[SuppressMessage("SonarAnalyzer.CSharp", "S107", Justification = "Constructor receives cohesive authentication dependencies through dependency injection.")]
public sealed class IzipaySessionService(ICompanyRepository companyRepository, ISecurityRepository securityRepository, IPaymentAttemptRepository paymentAttemptRepository, ICouponRepository couponRepository, IPlanQuoteService quotes, ISubscriptionOrderService orders, IIzipaySessionGateway gateway, CheckoutOptions orderOptions, IzipayCheckoutOptions sessionOptions, TimeProvider clock, IVerifiedPaymentRepository payments = null, IAuditLog audit = null) : IIzipaySessionService
{
    /// <summary>Reserva la correlación antes de solicitar el token de un solo uso.</summary>
    /// <param name="companyId">Empresa activa.</param>
    /// <param name="userId">Usuario del token (debe ser el propietario de la cuenta).</param>
    /// <param name="orderId">Orden de contratación.</param>
    /// <param name="request">Condiciones aceptadas.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>El token efímero y la correlación; nunca se guarda el token.</returns>
#pragma warning disable S3776 // Las comprobaciones replican las del checkout, una tras otra.
    public async Task<ApiResponse<IzipayCheckoutSession>> PrepareAsync(int companyId, Guid userId, Guid orderId, IzipaySessionRequest request, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (orderId == Guid.Empty || request is not { AcceptsTerms: true, Terms: not null })
        {
            return ApiResponse<IzipayCheckoutSession>.Invalid("terms", AppResponseMessages.BusinessErrors.Validation122, AppResponseCodes.Messages.BusinessErrors.Validation122);
        }

        if (!await companyRepository.IsOwnerAsync(companyId, userId, cancellationToken))
        {
            return ApiResponse<IzipayCheckoutSession>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden046, AppResponseCodes.Messages.BusinessErrors.Forbidden046);
        }

        var accountId = await securityRepository.CompanyAccountAsync(companyId, cancellationToken);
        var order = accountId is null ? null : await paymentAttemptRepository.GetOrderAsync(accountId.Value, orderId, cancellationToken);
        if (order is null)
        {
            return ApiResponse<IzipayCheckoutSession>.NotFound(AppResponseMessages.BusinessErrors.NotFound018, AppResponseCodes.Messages.BusinessErrors.NotFound018);
        }

        var now = clock.GetUtcNow().UtcDateTime;
        if (order.CustomProposalId is not null && !CustomOrderValidator.Matches(order, userId, now))
        {
            return ApiResponse<IzipayCheckoutSession>.Conflict(AppResponseMessages.BusinessErrors.Conflict030, AppResponseCodes.Messages.BusinessErrors.Conflict030);
        }

        var couponReservation = await couponRepository.GetReservationAsync(accountId.Value, order.Id, cancellationToken);
        var terms = request.Terms;
        if (!Enum.TryParse<BillingCycle>(order.Cycle, out var cycle) || !Enum.IsDefined(cycle) || terms.PlanCode != order.PlanCode || terms.Cycle != cycle
            || terms.Amount != order.Amount || terms.MaxCompanies != order.MaxCompanies || terms.MaxUsers != order.MaxUsers
            || terms.MaxMonthlyDocuments != order.MaxMonthlyDocuments || terms.AllowsApi != order.AllowsApi || !CouponConditionValidator.Matches(order, couponReservation, terms.Coupon))
        {
            return ApiResponse<IzipayCheckoutSession>.Conflict(AppResponseMessages.BusinessErrors.Conflict153, AppResponseCodes.Messages.BusinessErrors.Conflict153);
        }

        if (couponReservation is not null && (couponReservation.Status != CouponRedemptionStatus.Reserved || !couponReservation.Coupon.Active))
        {
            return ApiResponse<IzipayCheckoutSession>.Conflict(AppResponseMessages.BusinessErrors.Conflict034, AppResponseCodes.Messages.BusinessErrors.Conflict034);
        }

        var publicData = gateway.Available() ? gateway.PublicData() : null;
        if (orderOptions.ValidityMinutes is <= 0 or > 525600 || sessionOptions.SessionMinutes is <= 0 or > 15 || string.IsNullOrWhiteSpace(publicData?.MerchantCode))
        {
            return ApiResponse<IzipayCheckoutSession>.Conflict(AppResponseMessages.BusinessErrors.Conflict154, AppResponseCodes.Messages.BusinessErrors.Conflict154);
        }

        var expiresOrder = OrderExpiration(order, couponReservation, orderOptions.ValidityMinutes);
        if (expiresOrder is null || expiresOrder <= now || order.Amount <= 0)
        {
            return ApiResponse<IzipayCheckoutSession>.Conflict(AppResponseMessages.BusinessErrors.Conflict155, AppResponseCodes.Messages.BusinessErrors.Conflict155);
        }

        if (order.SourcePeriodId is not null)
        {
            // Cambio de plan: debe estar aceptado por el mismo titular y seguir vigente (período, precio y crédito).
            if (order.ChangeAcceptedBy != userId || order.ChangeAcceptedAt is null)
            {
                return ApiResponse<IzipayCheckoutSession>.Conflict(AppResponseMessages.BusinessErrors.Conflict035, AppResponseCodes.Messages.BusinessErrors.Conflict035);
            }

            var detail = new SubscriptionOrderDetail(order.PublicId, order.PlanCode, order.PlanName, cycle, order.Amount, order.CreatedAt, order.MaxCompanies, order.MaxUsers, order.MaxMonthlyDocuments, order.AllowsApi, order.ChangeOnFinish, order.ProposedStart, order.ProposedEnd, order.ProposedCredit, order.ProposedCost, order.QuoteExpiresAt, order.ProposedPeriodPrice, order.PromoDiscount, order.CustomProposalId is not null);
            var current = await orders.AcceptChangeAsync(companyId, userId, orderId, new ChangeAcceptanceRequest(true, detail), cancellationToken);
            if (!current.Status)
            {
                return ApiResponse<IzipayCheckoutSession>.Conflict(current.Message, current.MessageCode);
            }
        }
        else if (order.CustomProposalId is null)
        {
            var quote = await quotes.QueryAsync(companyId, userId, new PlanQuoteRequest(order.PlanCode, cycle), cancellationToken);
            if (!quote.Status || quote.Value.ReferentialAmount != order.Amount + (couponReservation?.Discount ?? 0))
            {
                return ApiResponse<IzipayCheckoutSession>.Conflict(AppResponseMessages.BusinessErrors.Conflict156, AppResponseCodes.Messages.BusinessErrors.Conflict156);
            }
        }

        var transaction = Guid.NewGuid().ToString("N");
        var number = "I" + Convert.ToHexString(RandomNumberGenerator.GetBytes(7));
        var expiresSession = new[] { expiresOrder.Value, now.AddMinutes(sessionOptions.SessionMinutes) }.Min();
        var attempt = new PaymentAttempt { SubscriptionOrderId = order.Id, Method = PaymentAttemptMethod.Izipay, Status = PaymentAttemptStatus.Preparing, ExpiresAt = expiresOrder.Value, AcceptedBy = userId, AcceptedAt = now, IzipaySession = new IzipaySession { Transaction = transaction, OrderNumber = number, ExpiresAt = expiresSession } };
        var reservation = await paymentAttemptRepository.ReserveAsync(accountId.Value, attempt, cancellationToken);
        if (reservation != PaymentReservationResult.Created)
        {
            return ApiResponse<IzipayCheckoutSession>.Conflict(AppResponseMessages.BusinessErrors.Conflict157, AppResponseCodes.Messages.BusinessErrors.Conflict157);
        }

        string token = null;
        try
        {
            token = await gateway.GenerateAsync(transaction, number, order.Amount, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or InvalidOperationException or ArgumentException)
        {
            // La respuesta pudo perderse; la reserva se conserva para conciliación.
        }

        var received = !string.IsNullOrWhiteSpace(token) && clock.GetUtcNow().UtcDateTime < expiresSession;
        var finished = await paymentAttemptRepository.FinishIzipaySessionAsync(attempt.Id, transaction, received, CancellationToken.None);
        if (!received || !finished)
        {
            return ApiResponse<IzipayCheckoutSession>.Conflict(AppResponseMessages.BusinessErrors.Conflict158, AppResponseCodes.Messages.BusinessErrors.Conflict158);
        }

        if (audit is not null)
        {
            await audit.RegisterAsync(new AuditLog { AccountId = accountId, CompanyId = companyId, Action = Common.Security.AuditActions.PreparedIzipaySession, Entity = nameof(IzipaySession), EntityId = transaction, Detail = System.Text.Json.JsonSerializer.Serialize(new { Order = order.PublicId, order.Amount }) }, CancellationToken.None);
        }

        return ApiResponse<IzipayCheckoutSession>.Ok(new IzipayCheckoutSession
        {
            Token = token,
            Transaction = transaction,
            OrderNumber = number,
            ExpiresAt = expiresSession,
            MerchantCode = publicData.MerchantCode,
            Amount = order.Amount,
            Currency = "PEN",
            RsaKey = publicData.RsaKey,
            NotificationUrl = publicData.NotificationUrl
        }, AppResponseMessages.EndpointOperations.SubscriptionPrepareSessionIzipay, AppResponseCodes.Messages.EndpointOperations.SubscriptionPrepareSessionIzipay);
    }

    /// <summary>Consulta el intento Izipay de una orden propia. No consulta al proveedor ni entrega el token.</summary>
    /// <param name="companyId">Empresa activa.</param>
    /// <param name="userId">Usuario del token (debe ser el propietario).</param>
    /// <param name="orderId">Orden de contratación.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>El estado del intento.</returns>
    public async Task<ApiResponse<IzipaySessionStatus>> GetAsync(int companyId, Guid userId, Guid orderId, CancellationToken cancellationToken = default)
    {
        if (!await companyRepository.IsOwnerAsync(companyId, userId, cancellationToken))
        {
            return ApiResponse<IzipaySessionStatus>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden018, AppResponseCodes.Messages.BusinessErrors.Forbidden018);
        }

        var accountId = await securityRepository.CompanyAccountAsync(companyId, cancellationToken);
        var order = accountId is null ? null : await paymentAttemptRepository.GetOrderAsync(accountId.Value, orderId, cancellationToken);
        var attempt = order is null ? null : await paymentAttemptRepository.GetAsync(order.Id, cancellationToken);
        var session = attempt?.IzipaySession?.Transaction is null ? null : (await paymentAttemptRepository.GetByIzipayTransactionAsync(attempt.IzipaySession.Transaction, cancellationToken))?.IzipaySession;
        if (attempt is null || attempt.Method != PaymentAttemptMethod.Izipay || session is null)
        {
            return ApiResponse<IzipaySessionStatus>.NotFound(AppResponseMessages.BusinessErrors.NotFound038, AppResponseCodes.Messages.BusinessErrors.NotFound038);
        }

        var payment = payments is null ? null : await payments.GetAsync(attempt.Id, cancellationToken);
        var status = payment switch
        {
            { RequiredReview: true } => "in-review",
            not null => "payment-recorded",
            _ => attempt.Status switch
            {
                PaymentAttemptStatus.Preparing => "preparing",
                PaymentAttemptStatus.Prepared => "prepared",
                PaymentAttemptStatus.ClosedWithoutPayment => "closed-without-payment",
                _ => "unknown-result"
            }
        };

        return ApiResponse<IzipaySessionStatus>.Ok(new IzipaySessionStatus(status, session.Transaction, session.OrderNumber, session.ExpiresAt, payment is not null, payment?.RequiredReview == true), AppResponseMessages.EndpointOperations.SubscriptionQueryIzipay, AppResponseCodes.Messages.EndpointOperations.SubscriptionQueryIzipay);
    }

    /// <summary>
    /// Hasta cuándo se puede pagar la orden: la reserva del cupón, la cotización (cambio de plan) o, si no, los minutos
    /// de vigencia desde que se creó (o la propuesta personalizada, si vence antes).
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