using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Verifica eventos y órdenes directamente contra la pasarela de prueba.</summary>
public sealed class ProcesadorEventosPago(IPasarelaEventos eventos, IPasarelaOrdenes pasarela, ICheckoutService checkout, IPasarelaCargos pasarelaCargos = null, ICargosTokenizadosService cargos = null) : IProcesadorEventosPago
{
    /// <inheritdoc />
#pragma warning disable S3776
    public async Task<Resultado<bool>> ProcesarAsync(string eventoId, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (string.IsNullOrWhiteSpace(eventoId) || !eventoId.StartsWith("evt_test_", StringComparison.Ordinal) || eventoId.Length > 100 || eventoId.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_'))
        {
            return Resultado<bool>.Invalido("evento", "El identificador del evento de prueba no es válido.");
        }

        if (!pasarela.Disponible())
        {
            return Resultado<bool>.Conflicto("La pasarela de prueba no está disponible.");
        }

        EventoPasarela evento;
        try
        {
            evento = await eventos.ConsultarEventoAsync(eventoId, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or InvalidOperationException or ArgumentException)
        {
            return Resultado<bool>.Conflicto("No se pudo consultar el evento al proveedor.");
        }

        if (evento is null || evento.Id != eventoId)
        {
            return Resultado<bool>.Conflicto("El evento consultado no coincide con la notificación.");
        }

        if (evento.Tipo is "charge.creation.succeeded" or "charge.capture.succeeded")
        {
            if (pasarelaCargos is null || cargos is null || !pasarelaCargos.Disponible())
            {
                return Resultado<bool>.Conflicto("Los cargos de prueba no están disponibles.");
            }

            CargoPasarela cargo;
            try
            {
                cargo = await pasarelaCargos.ConsultarAsync(evento.ReferenciaOrden, cancellationToken);
            }
            catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or InvalidOperationException or ArgumentException)
            {
                return Resultado<bool>.Conflicto("No se pudo consultar el cargo al proveedor.");
            }

            if (cargo is null || cargo.Id != evento.ReferenciaOrden)
            {
                return Resultado<bool>.Conflicto("El cargo consultado no coincide con el evento.");
            }

            return await cargos.ProcesarCargoConsultadoAsync(cargo, cancellationToken);
        }

        if (evento.Tipo is "charge.update.succeeded" or "charge.expired" or "refund.creation.succeeded" or "refund.update.succeeded")
        {
            if (pasarelaCargos is null || cargos is null || !pasarelaCargos.Disponible())
            {
                return Resultado<bool>.Conflicto("Los cargos de prueba no están disponibles.");
            }

            var referenciaCargo = evento.Tipo.StartsWith("refund.", StringComparison.Ordinal) ? evento.ReferenciaCargo : evento.ReferenciaOrden;
            if (string.IsNullOrWhiteSpace(referenciaCargo))
            {
                return Resultado<bool>.Conflicto("El evento no identifica el cargo relacionado.");
            }

            CargoPasarela cargo;
            try
            {
                cargo = await pasarelaCargos.ConsultarAsync(referenciaCargo, cancellationToken);
            }
            catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or InvalidOperationException or ArgumentException)
            {
                return Resultado<bool>.Conflicto("No se pudo consultar el cargo al proveedor.");
            }

            if (cargo is null || cargo.Id != referenciaCargo)
            {
                return Resultado<bool>.Conflicto("El cargo consultado no coincide con el evento.");
            }

            return await cargos.ProcesarIncidenciaAsync(cargo, cancellationToken);
        }

        if (evento.Tipo != "order.status.changed")
        {
            return Resultado<bool>.Ok(false);
        }

        OrdenPasarela orden;
        try
        {
            orden = await pasarela.ConsultarAsync(evento.ReferenciaOrden, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or InvalidOperationException or ArgumentException)
        {
            return Resultado<bool>.Conflicto("No se pudo consultar la orden al proveedor.");
        }

        if (orden is null || orden.Id != evento.ReferenciaOrden)
        {
            return Resultado<bool>.Conflicto("La orden consultada no coincide con el evento.");
        }

        return await checkout.ProcesarOrdenConsultadaAsync(orden, cancellationToken);
    }
}