using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using System.Diagnostics.CodeAnalysis;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Consulta una referencia de prueba al proveedor antes de intentar aplicarla.</summary>
[SuppressMessage("SonarAnalyzer.CSharp", "S107", Justification = "Constructor receives cohesive authentication dependencies through dependency injection.")]
public sealed class AdministrativeReconciliationService(IUserRepository userRepository, IPaymentAttemptRepository paymentAttemptRepository, IAuditLog audit, IOrderGateway orders, IChargeGateway chargeGateway, ICheckoutService checkout, ITokenizedChargesService charges, TimeProvider clock, PaymentReconciliationOptions reconciliationOptions = null) : IAdministrativeReconciliationService
{
    /// <summary>Conciliación administrativa auditada sin reenviar ni crear cargos.</summary>
#pragma warning disable S3776
    public async Task<ApiResponse<bool>> ReconcileAsync(Guid operatorId, Guid orderId, AdministrativeReconciliationRequest request, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        var reference = request?.ProviderReference?.Trim();
        var reason = request?.Reason?.Trim();
        if (orderId == Guid.Empty || string.IsNullOrWhiteSpace(reason) || reason.Length > 500 || string.IsNullOrWhiteSpace(reference) || reference.Length > 100
            || reference.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_') || !(reference.StartsWith("ord_test_", StringComparison.Ordinal) || reference.StartsWith("chr_test_", StringComparison.Ordinal)))
        {
            return ApiResponse<bool>.Invalid("request", AppResponseMessages.BusinessErrors.Validation079, AppResponseCodes.Messages.BusinessErrors.Validation079);
        }

        var operatorName = await userRepository.GetByPublicIdAsync(operatorId, cancellationToken);
        if (operatorName is not { Active: true, MfaEnabled: true })
        {
            return ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden021, AppResponseCodes.Messages.BusinessErrors.Forbidden021);
        }

        var attempt = await paymentAttemptRepository.GetByPublicOrderAsync(orderId, cancellationToken);
        if (attempt?.Order is null || attempt.Method == PaymentAttemptMethod.Order && !reference.StartsWith("ord_test_", StringComparison.Ordinal)
            || (attempt.Method is PaymentAttemptMethod.TokenizedCharge or PaymentAttemptMethod.RecurringCharge) && !reference.StartsWith("chr_test_", StringComparison.Ordinal))
        {
            return ApiResponse<bool>.NotFound(AppResponseMessages.BusinessErrors.NotFound023, AppResponseCodes.Messages.BusinessErrors.NotFound023);
        }

        await audit.RegisterAsync(new AuditLog { AccountId = attempt.Order.AccountId, UserId = operatorName.Id, Action = "platform.payments.reconcile", Entity = nameof(PaymentAttempt), EntityId = attempt.PublicId.ToString(), Detail = System.Text.Json.JsonSerializer.Serialize(new { Reason = reason }), Date = clock.GetUtcNow().UtcDateTime }, cancellationToken);
        try
        {
            if (attempt.Method == PaymentAttemptMethod.Order && orders.Available())
            {
                var order = await orders.QueryAsync(reference, cancellationToken);
                if (order is null || order.Id != reference || order.Number != orderId.ToString("N"))
                {
                    return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict072, AppResponseCodes.Messages.BusinessErrors.Conflict072);
                }

                return (await checkout.ProcessQueriedOrderAsync(order, cancellationToken)).WithSuccessMessage(AppResponseMessages.EndpointOperations.PlatformPanelReconcile, AppResponseCodes.Messages.EndpointOperations.PlatformPanelReconcile);
            }

            if ((attempt.Method is PaymentAttemptMethod.TokenizedCharge or PaymentAttemptMethod.RecurringCharge) && chargeGateway.Available())
            {
                var charge = await chargeGateway.QueryAsync(reference, cancellationToken);
                if (charge is null || charge.Id != reference || charge.OrderId != orderId)
                {
                    return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict073, AppResponseCodes.Messages.BusinessErrors.Conflict073);
                }

                return (await charges.ProcessQueriedChargeAsync(charge, cancellationToken)).WithSuccessMessage(AppResponseMessages.EndpointOperations.PlatformPanelReconcile, AppResponseCodes.Messages.EndpointOperations.PlatformPanelReconcile);
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or InvalidOperationException or ArgumentException)
        {
            return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict074, AppResponseCodes.Messages.BusinessErrors.Conflict074);
        }

        return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict075, AppResponseCodes.Messages.BusinessErrors.Conflict075);
    }

    /// <summary>
    /// Cierra sin cobro el intento vencido de una orden para que deje de bloquear nuevos pagos. Nunca reenvía ni anula un
    /// cobro: exige que el operador confirme que revisó el proveedor y, si el intento tiene referencia de Culqi y la
    /// pasarela está disponible, la consulta primero y se niega si el proveedor informa pago o no responde. Un cobro que
    /// llegue después queda para revisión y no activa nada.
    /// </summary>
    /// <param name="operatorId">Operador de plataforma (permiso de resolver pagos y MFA).</param>
    /// <param name="orderId">Orden del intento.</param>
    /// <param name="request">Motivo y confirmación.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Verdadero si quedó cerrado.</returns>
#pragma warning disable S3776 // Cada comprobación responde con su mensaje.
    public async Task<ApiResponse<bool>> CloseWithoutPaymentAsync(Guid operatorId, Guid orderId, AttemptClosingRequest request, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        var reason = request?.Reason?.Trim();
        if (orderId == Guid.Empty || request is not { ConfirmsWithoutCharge: true } || string.IsNullOrWhiteSpace(reason) || reason.Length > 500)
        {
            return ApiResponse<bool>.Invalid("request", AppResponseMessages.BusinessErrors.Validation080, AppResponseCodes.Messages.BusinessErrors.Validation080);
        }

        if (reconciliationOptions is not { ClosingGraceHours: > 0 and <= 8760 })
        {
            return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict076, AppResponseCodes.Messages.BusinessErrors.Conflict076);
        }

        var attempt = await paymentAttemptRepository.GetByPublicOrderAsync(orderId, cancellationToken);
        if (attempt?.Order is null)
        {
            return ApiResponse<bool>.NotFound(AppResponseMessages.BusinessErrors.NotFound024, AppResponseCodes.Messages.BusinessErrors.NotFound024);
        }

        // Con referencia de Culqi y pasarela disponible, el proveedor tiene la última palabra antes de cerrar.
        if (attempt.ProviderReference is { } reference)
        {
            try
            {
                if (attempt.Method == PaymentAttemptMethod.Order && orders.Available())
                {
                    var order = await orders.QueryAsync(reference, cancellationToken);
                    // Solo estados que en Culqi indican que la orden ya no se cobró; cualquier otro (incluido uno nuevo) se rechaza.
                    if (order is null || order.Id != reference || order.Status is not ("pending" or "expired" or "deleted"))
                    {
                        return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict077, AppResponseCodes.Messages.BusinessErrors.Conflict077);
                    }
                }
                else if (attempt.Method is PaymentAttemptMethod.TokenizedCharge or PaymentAttemptMethod.RecurringCharge && chargeGateway.Available())
                {
                    var charge = await chargeGateway.QueryAsync(reference, cancellationToken);
                    if (charge is null || charge.Id != reference || charge.Paid || charge.Captured)
                    {
                        return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict078, AppResponseCodes.Messages.BusinessErrors.Conflict078);
                    }
                }
            }
            catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or InvalidOperationException or ArgumentException)
            {
                return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict079, AppResponseCodes.Messages.BusinessErrors.Conflict079);
            }
        }

        var result = await paymentAttemptRepository.CloseWithoutPaymentAsync(orderId, operatorId, reason, TimeSpan.FromHours(reconciliationOptions.ClosingGraceHours), clock.GetUtcNow().UtcDateTime, cancellationToken);
        return result switch
        {
            AttemptClosingResult.Closed => ApiResponse<bool>.Ok(true, AppResponseMessages.EndpointOperations.PlatformPanelCloseAttempt, AppResponseCodes.Messages.EndpointOperations.PlatformPanelCloseAttempt),
            AttemptClosingResult.NotFound => ApiResponse<bool>.NotFound(AppResponseMessages.BusinessErrors.NotFound024, AppResponseCodes.Messages.BusinessErrors.NotFound024),
            AttemptClosingResult.HasPayment => ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict080, AppResponseCodes.Messages.BusinessErrors.Conflict080),
            AttemptClosingResult.NotExpired => ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict081, AppResponseCodes.Messages.BusinessErrors.Conflict081),
            AttemptClosingResult.ValidNotOperator => ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden021, AppResponseCodes.Messages.BusinessErrors.Forbidden021),
            _ => ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict082, AppResponseCodes.Messages.BusinessErrors.Conflict082)
        };
    }
}