using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Verifica eventos y órdenes directamente contra la pasarela de prueba.</summary>
public sealed class PaymentEventProcessor(IEventGateway events, IOrderGateway gateway, ICheckoutService checkout, IChargeGateway chargeGateway = null, ITokenizedChargesService charges = null) : IPaymentEventProcessor
{
    /// <summary>Consulta el evento y el pago al proveedor antes de aplicar cambios.</summary>
#pragma warning disable S3776
    public async Task<ApiResponse<bool>> ProcessAsync(string eventId, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (string.IsNullOrWhiteSpace(eventId) || !eventId.StartsWith("evt_test_", StringComparison.Ordinal) || eventId.Length > 100 || eventId.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_'))
        {
            return ApiResponse<bool>.Invalid("eventItem", AppResponseMessages.BusinessErrors.Validation109, AppResponseCodes.Messages.BusinessErrors.Validation109);
        }

        if (!gateway.Available())
        {
            return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict075, AppResponseCodes.Messages.BusinessErrors.Conflict075);
        }

        GatewayEvent eventItem;
        try
        {
            eventItem = await events.QueryEventAsync(eventId, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or InvalidOperationException or ArgumentException)
        {
            return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict127, AppResponseCodes.Messages.BusinessErrors.Conflict127);
        }

        if (eventItem is null || eventItem.Id != eventId)
        {
            return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict128, AppResponseCodes.Messages.BusinessErrors.Conflict128);
        }

        if (eventItem.Type is "charge.creation.succeeded" or "charge.capture.succeeded")
        {
            if (chargeGateway is null || charges is null || !chargeGateway.Available())
            {
                return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict037, AppResponseCodes.Messages.BusinessErrors.Conflict037);
            }

            GatewayCharge charge;
            try
            {
                charge = await chargeGateway.QueryAsync(eventItem.OrderReference, cancellationToken);
            }
            catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or InvalidOperationException or ArgumentException)
            {
                return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict129, AppResponseCodes.Messages.BusinessErrors.Conflict129);
            }

            if (charge is null || charge.Id != eventItem.OrderReference)
            {
                return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict130, AppResponseCodes.Messages.BusinessErrors.Conflict130);
            }

            return await charges.ProcessQueriedChargeAsync(charge, cancellationToken);
        }

        if (eventItem.Type is "charge.update.succeeded" or "charge.expired" or "refund.creation.succeeded" or "refund.update.succeeded")
        {
            if (chargeGateway is null || charges is null || !chargeGateway.Available())
            {
                return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict037, AppResponseCodes.Messages.BusinessErrors.Conflict037);
            }

            var chargeReference = eventItem.Type.StartsWith("refund.", StringComparison.Ordinal) ? eventItem.ChargeReference : eventItem.OrderReference;
            if (string.IsNullOrWhiteSpace(chargeReference))
            {
                return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict131, AppResponseCodes.Messages.BusinessErrors.Conflict131);
            }

            GatewayCharge charge;
            try
            {
                charge = await chargeGateway.QueryAsync(chargeReference, cancellationToken);
            }
            catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or InvalidOperationException or ArgumentException)
            {
                return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict129, AppResponseCodes.Messages.BusinessErrors.Conflict129);
            }

            if (charge is null || charge.Id != chargeReference)
            {
                return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict130, AppResponseCodes.Messages.BusinessErrors.Conflict130);
            }

            return await charges.ProcessIncidentAsync(charge, cancellationToken);
        }

        if (eventItem.Type != "order.status.changed")
        {
            return ApiResponse<bool>.Ok(false);
        }

        GatewayOrder order;
        try
        {
            order = await gateway.QueryAsync(eventItem.OrderReference, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or InvalidOperationException or ArgumentException)
        {
            return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict132, AppResponseCodes.Messages.BusinessErrors.Conflict132);
        }

        if (order is null || order.Id != eventItem.OrderReference)
        {
            return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict133, AppResponseCodes.Messages.BusinessErrors.Conflict133);
        }

        return await checkout.ProcessQueriedOrderAsync(order, cancellationToken);
    }
}