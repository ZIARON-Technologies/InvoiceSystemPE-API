using InvoiceSystemPE.Common;
using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Verifica eventos y órdenes directamente contra la pasarela de prueba.</summary>
public sealed class ProcesadorEventosPago(IPasarelaEventos eventos, IPasarelaOrdenes pasarela, ICheckoutService checkout, IPasarelaCargos pasarelaCargos = null, ICargosTokenizadosService cargos = null) : IProcesadorEventosPago
{
    /// <inheritdoc />
#pragma warning disable S3776
    public async Task<ApiResponse<bool>> ProcesarAsync(string eventoId, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (string.IsNullOrWhiteSpace(eventoId) || !eventoId.StartsWith("evt_test_", StringComparison.Ordinal) || eventoId.Length > 100 || eventoId.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_'))
        {
            return ApiResponse<bool>.Invalid("evento", AppResponseMessages.BusinessErrors.Validation109, AppResponseCodes.Messages.BusinessErrors.Validation109);
        }

        if (!pasarela.Disponible())
        {
            return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict075, AppResponseCodes.Messages.BusinessErrors.Conflict075);
        }

        EventoPasarela evento;
        try
        {
            evento = await eventos.ConsultarEventoAsync(eventoId, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or InvalidOperationException or ArgumentException)
        {
            return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict127, AppResponseCodes.Messages.BusinessErrors.Conflict127);
        }

        if (evento is null || evento.Id != eventoId)
        {
            return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict128, AppResponseCodes.Messages.BusinessErrors.Conflict128);
        }

        if (evento.Tipo is "charge.creation.succeeded" or "charge.capture.succeeded")
        {
            if (pasarelaCargos is null || cargos is null || !pasarelaCargos.Disponible())
            {
                return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict037, AppResponseCodes.Messages.BusinessErrors.Conflict037);
            }

            CargoPasarela cargo;
            try
            {
                cargo = await pasarelaCargos.ConsultarAsync(evento.ReferenciaOrden, cancellationToken);
            }
            catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or InvalidOperationException or ArgumentException)
            {
                return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict129, AppResponseCodes.Messages.BusinessErrors.Conflict129);
            }

            if (cargo is null || cargo.Id != evento.ReferenciaOrden)
            {
                return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict130, AppResponseCodes.Messages.BusinessErrors.Conflict130);
            }

            return await cargos.ProcesarCargoConsultadoAsync(cargo, cancellationToken);
        }

        if (evento.Tipo is "charge.update.succeeded" or "charge.expired" or "refund.creation.succeeded" or "refund.update.succeeded")
        {
            if (pasarelaCargos is null || cargos is null || !pasarelaCargos.Disponible())
            {
                return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict037, AppResponseCodes.Messages.BusinessErrors.Conflict037);
            }

            var referenciaCargo = evento.Tipo.StartsWith("refund.", StringComparison.Ordinal) ? evento.ReferenciaCargo : evento.ReferenciaOrden;
            if (string.IsNullOrWhiteSpace(referenciaCargo))
            {
                return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict131, AppResponseCodes.Messages.BusinessErrors.Conflict131);
            }

            CargoPasarela cargo;
            try
            {
                cargo = await pasarelaCargos.ConsultarAsync(referenciaCargo, cancellationToken);
            }
            catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or InvalidOperationException or ArgumentException)
            {
                return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict129, AppResponseCodes.Messages.BusinessErrors.Conflict129);
            }

            if (cargo is null || cargo.Id != referenciaCargo)
            {
                return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict130, AppResponseCodes.Messages.BusinessErrors.Conflict130);
            }

            return await cargos.ProcesarIncidenciaAsync(cargo, cancellationToken);
        }

        if (evento.Tipo != "order.status.changed")
        {
            return ApiResponse<bool>.Ok(false);
        }

        OrdenPasarela orden;
        try
        {
            orden = await pasarela.ConsultarAsync(evento.ReferenciaOrden, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or InvalidOperationException or ArgumentException)
        {
            return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict132, AppResponseCodes.Messages.BusinessErrors.Conflict132);
        }

        if (orden is null || orden.Id != evento.ReferenciaOrden)
        {
            return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict133, AppResponseCodes.Messages.BusinessErrors.Conflict133);
        }

        return await checkout.ProcesarOrdenConsultadaAsync(orden, cancellationToken);
    }
}