using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Procesa notificaciones (IPN) de Izipay.</summary>
/// <remarks>
/// Reglas: la firma se valida sobre el <c>payloadHttp</c> original y cada dato procede de ese texto firmado; la transacción
/// de la cabecera, del cuerpo y del texto firmado deben coincidir; el comercio es el configurado; la orden, la moneda
/// (PEN) y el importe deben coincidir con el intento Izipay reservado. Solo el código <c>00</c> registra un pago. Si el
/// intento no llegó a entregar el token (resultado desconocido), el pago queda para revisión y no activa nada. La firma
/// no trae fecha: la protección contra repeticiones es la idempotencia (un pago por intento y referencia única).
/// </remarks>
public sealed class IzipayNotificationProcessor(IIzipayNotificationChecker checker, IPaymentAttemptRepository paymentAttemptRepository, IVerifiedPaymentRepository verifiedPaymentRepository, IPaymentApplicationRepository paymentApplicationRepository, IAuditLog audit, TimeProvider clock) : IIzipayNotificationProcessor
{
    /// <summary>Prefijo de la referencia del pago, para que nunca choque con la de otra pasarela.</summary>
    public const string ReferencePrefix = "izipay:";

    /// <summary>Código de Izipay para una operación autorizada.</summary>
    private const string AuthorizedCode = "00";

    /// <summary>
    /// Verifica, correlaciona y, si corresponde, registra el pago y aplica el período. Repetir la misma notificación no
    /// repite nada (idempotente por intento y por transacción).
    /// </summary>
    /// <param name="notification">Notificación recibida.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Verdadero si quedó un pago registrado; falso si se descartó sin error (no aplica, rechazada o no coincide).</returns>
#pragma warning disable S3776
    public async Task<ApiResponse<bool>> ProcessAsync(ReceivedIzipayNotification notification, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (!checker.Available())
        {
            return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict134, AppResponseCodes.Messages.BusinessErrors.Conflict134);
        }

        var header = notification?.HeaderTransaction;
        if (header is not { Length: >= 5 and <= 40 } || header != notification.BodyTransaction || string.IsNullOrEmpty(notification.PayloadHttp) || string.IsNullOrEmpty(notification.Signature))
        {
            return ApiResponse<bool>.Invalid("transactionId", AppResponseMessages.BusinessErrors.Validation110, AppResponseCodes.Messages.BusinessErrors.Validation110);
        }

        var data = checker.Verify(notification.PayloadHttp, notification.Signature);
        if (data is null || data.Transaction != header)
        {
            Common.Observability.SystemTelemetry.PaymentNotifications.Add(1, new KeyValuePair<string, object>("pasarela", "izipay"), new KeyValuePair<string, object>("resultado", "invalid-signature"));
            return ApiResponse<bool>.Invalid("signature", AppResponseMessages.BusinessErrors.Validation111, AppResponseCodes.Messages.BusinessErrors.Validation111);
        }

        var attempt = await paymentAttemptRepository.GetByIzipayTransactionAsync(data.Transaction, cancellationToken);
        if (attempt?.Order is null || attempt.IzipaySession is null)
        {
            // Firmada pero sin intento local: se confirma la recepción para no recibir reintentos y se audita.
            await AuditAsync(null, header, AuditResults.Failed, "no-attempt", cancellationToken);
            return ApiResponse<bool>.Ok(false);
        }

        var accountId = attempt.Order.AccountId;
        if (attempt.IzipaySession.OrderNumber != data.OrderNumber || data.Currency != "PEN" || data.Amount != attempt.Order.Amount)
        {
            await AuditAsync(accountId, header, AuditResults.Failed, "mismatch", cancellationToken);
            return ApiResponse<bool>.Ok(false);
        }

        if (data.Code != AuthorizedCode)
        {
            await AuditAsync(accountId, header, AuditResults.Failed, "no-autorizado:" + data.Code, cancellationToken);
            return ApiResponse<bool>.Ok(false);
        }

        var reference = ReferencePrefix + data.Transaction;
        var previous = await verifiedPaymentRepository.GetAsync(attempt.Id, cancellationToken);
        if (previous is not null && previous.ProviderReference != reference)
        {
            await AuditAsync(accountId, header, AuditResults.Failed, "other-reference", cancellationToken);
            return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict135, AppResponseCodes.Messages.BusinessErrors.Conflict135);
        }

        var payment = previous ?? await verifiedPaymentRepository.RegisterAsync(new VerifiedPayment
        {
            PaymentAttemptId = attempt.Id,
            ProviderReference = reference,
            Amount = attempt.Order.Amount,
            Currency = data.Currency,
            VerifiedAt = clock.GetUtcNow().UtcDateTime,
            RequiredReview = attempt.Status != PaymentAttemptStatus.Prepared
        }, cancellationToken);

        SubscriptionPeriod period = null;
        if (!payment.RequiredReview)
        {
            // Aplicar es idempotente: si una notificación repetida llega después de un corte, completa lo pendiente.
            var now = clock.GetUtcNow().UtcDateTime;
            period = await paymentApplicationRepository.ApplyFromTestAsync(accountId, payment.Id, now, cancellationToken)
                ?? await paymentApplicationRepository.ApplyChangeAsync(accountId, payment.Id, now, cancellationToken);
        }

        if (previous is null)
        {
            var reason = period is null ? "no-period" : "aplicado";
            if (payment.RequiredReview)
            {
                reason = "revision";
            }

            await AuditAsync(accountId, header, AuditResults.Success, reason, cancellationToken);
        }

        return ApiResponse<bool>.Ok(true);
    }

    /// <summary>
    /// Audita la notificación sin datos del comprador ni de la tarjeta.
    /// </summary>
    /// <param name="accountId">Cuenta del intento, si se encontró.</param>
    /// <param name="transaction">Transacción.</param>
    /// <param name="result">Resultado de auditoría.</param>
    /// <param name="reason">Motivo corto.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Una tarea que termina al guardar.</returns>
    private Task AuditAsync(int? accountId, string transaction, string result, string reason, CancellationToken cancellationToken)
    {
        var type = reason.Split(':')[0];
        Common.Observability.SystemTelemetry.PaymentNotifications.Add(1, new KeyValuePair<string, object>("pasarela", "izipay"), new KeyValuePair<string, object>("resultado", type));
        return audit.RegisterAsync(new AuditLog
        {
            Action = AuditActions.NotifiedIzipayPayment,
            Result = result,
            AccountId = accountId,
            Entity = nameof(IzipaySession),
            EntityId = transaction,
            Detail = System.Text.Json.JsonSerializer.Serialize(new { Reason = reason })
        }, cancellationToken);
    }
}