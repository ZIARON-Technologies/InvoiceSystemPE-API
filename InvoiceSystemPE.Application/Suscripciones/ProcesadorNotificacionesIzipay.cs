using InvoiceSystemPE.Common;
using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Notificación de Izipay tal como llegó (sin interpretar).</summary>
/// <param name="TransaccionCabecera">Cabecera <c>transactionId</c>.</param>
/// <param name="TransaccionCuerpo">Campo <c>transactionId</c> del cuerpo.</param>
/// <param name="PayloadHttp">Campo <c>payloadHttp</c>: texto original firmado.</param>
/// <param name="Firma">Campo <c>signature</c>.</param>
public sealed record NotificacionIzipayRecibida(string TransaccionCabecera, string TransaccionCuerpo, string PayloadHttp, string Firma);

/// <summary>Procesa notificaciones (IPN) de Izipay.</summary>
public interface IProcesadorNotificacionesIzipay
{
    /// <summary>
    /// Verifica, correlaciona y, si corresponde, registra el pago y aplica el período. Repetir la misma notificación no
    /// repite nada (idempotente por intento y por transacción).
    /// </summary>
    /// <param name="notificacion">Notificación recibida.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Verdadero si quedó un pago registrado; falso si se descartó sin error (no aplica, rechazada o no coincide).</returns>
    Task<ApiResponse<bool>> ProcesarAsync(NotificacionIzipayRecibida notificacion, CancellationToken cancellationToken = default);
}

/// <inheritdoc />
/// <remarks>
/// Reglas: la firma se valida sobre el <c>payloadHttp</c> original y cada dato procede de ese texto firmado; la transacción
/// de la cabecera, del cuerpo y del texto firmado deben coincidir; el comercio es el configurado; la orden, la moneda
/// (PEN) y el importe deben coincidir con el intento Izipay reservado. Solo el código <c>00</c> registra un pago. Si el
/// intento no llegó a entregar el token (resultado desconocido), el pago queda para revisión y no activa nada. La firma
/// no trae fecha: la protección contra repeticiones es la idempotencia (un pago por intento y referencia única).
/// </remarks>
public sealed class ProcesadorNotificacionesIzipay(IVerificadorNotificacionIzipay verificador, IRepositorioIntentosPago intentos, IRepositorioPagosVerificados pagos, IRepositorioAplicacionPagos aplicacionPagos, IRegistroAuditoria auditoria, TimeProvider reloj) : IProcesadorNotificacionesIzipay
{
    /// <summary>Prefijo de la referencia del pago, para que nunca choque con la de otra pasarela.</summary>
    public const string PrefijoReferencia = "izipay:";

    /// <summary>Código de Izipay para una operación autorizada.</summary>
    private const string CodigoAutorizado = "00";

    /// <inheritdoc />
#pragma warning disable S3776
    public async Task<ApiResponse<bool>> ProcesarAsync(NotificacionIzipayRecibida notificacion, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (!verificador.Disponible())
        {
            return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict134, AppResponseCodes.Messages.BusinessErrors.Conflict134);
        }

        var cabecera = notificacion?.TransaccionCabecera;
        if (cabecera is not { Length: >= 5 and <= 40 } || cabecera != notificacion.TransaccionCuerpo || string.IsNullOrEmpty(notificacion.PayloadHttp) || string.IsNullOrEmpty(notificacion.Firma))
        {
            return ApiResponse<bool>.Invalid("transactionId", AppResponseMessages.BusinessErrors.Validation110, AppResponseCodes.Messages.BusinessErrors.Validation110);
        }

        var datos = verificador.Verificar(notificacion.PayloadHttp, notificacion.Firma);
        if (datos is null || datos.Transaccion != cabecera)
        {
            Common.Observabilidad.TelemetriaSistema.NotificacionesPago.Add(1, new KeyValuePair<string, object>("pasarela", "izipay"), new KeyValuePair<string, object>("resultado", "firma-invalida"));
            return ApiResponse<bool>.Invalid("signature", AppResponseMessages.BusinessErrors.Validation111, AppResponseCodes.Messages.BusinessErrors.Validation111);
        }

        var intento = await intentos.ObtenerPorTransaccionIzipayAsync(datos.Transaccion, cancellationToken);
        if (intento?.Orden is null || intento.SesionIzipay is null)
        {
            // Firmada pero sin intento local: se confirma la recepción para no recibir reintentos y se audita.
            await AuditarAsync(null, cabecera, ResultadosAuditoria.Fallido, "sin-intento", cancellationToken);
            return ApiResponse<bool>.Ok(false);
        }

        var cuentaId = intento.Orden.CuentaId;
        if (intento.SesionIzipay.NumeroOrden != datos.NumeroOrden || datos.Moneda != "PEN" || datos.Importe != intento.Orden.Importe)
        {
            await AuditarAsync(cuentaId, cabecera, ResultadosAuditoria.Fallido, "no-coincide", cancellationToken);
            return ApiResponse<bool>.Ok(false);
        }

        if (datos.Codigo != CodigoAutorizado)
        {
            await AuditarAsync(cuentaId, cabecera, ResultadosAuditoria.Fallido, "no-autorizado:" + datos.Codigo, cancellationToken);
            return ApiResponse<bool>.Ok(false);
        }

        var referencia = PrefijoReferencia + datos.Transaccion;
        var previo = await pagos.ObtenerAsync(intento.Id, cancellationToken);
        if (previo is not null && previo.ReferenciaProveedor != referencia)
        {
            await AuditarAsync(cuentaId, cabecera, ResultadosAuditoria.Fallido, "otra-referencia", cancellationToken);
            return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict135, AppResponseCodes.Messages.BusinessErrors.Conflict135);
        }

        var pago = previo ?? await pagos.RegistrarAsync(new PagoVerificado
        {
            IntentoPagoId = intento.Id,
            ReferenciaProveedor = referencia,
            Importe = intento.Orden.Importe,
            Moneda = datos.Moneda,
            VerificadoEl = reloj.GetUtcNow().UtcDateTime,
            RevisionRequerida = intento.Estado != EstadoIntentoPago.Preparado
        }, cancellationToken);

        PeriodoContratado periodo = null;
        if (!pago.RevisionRequerida)
        {
            // Aplicar es idempotente: si una notificación repetida llega después de un corte, completa lo pendiente.
            var ahora = reloj.GetUtcNow().UtcDateTime;
            periodo = await aplicacionPagos.AplicarDesdePruebaAsync(cuentaId, pago.Id, ahora, cancellationToken)
                ?? await aplicacionPagos.AplicarCambioAsync(cuentaId, pago.Id, ahora, cancellationToken);
        }

        if (previo is null)
        {
            var motivo = periodo is null ? "sin-periodo" : "aplicado";
            if (pago.RevisionRequerida)
            {
                motivo = "revision";
            }

            await AuditarAsync(cuentaId, cabecera, ResultadosAuditoria.Exito, motivo, cancellationToken);
        }

        return ApiResponse<bool>.Ok(true);
    }

    /// <summary>
    /// Audita la notificación sin datos del comprador ni de la tarjeta.
    /// </summary>
    /// <param name="cuentaId">Cuenta del intento, si se encontró.</param>
    /// <param name="transaccion">Transacción.</param>
    /// <param name="resultado">Resultado de auditoría.</param>
    /// <param name="motivo">Motivo corto.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Una tarea que termina al guardar.</returns>
    private Task AuditarAsync(int? cuentaId, string transaccion, string resultado, string motivo, CancellationToken cancellationToken)
    {
        var tipo = motivo.Split(':')[0];
        Common.Observabilidad.TelemetriaSistema.NotificacionesPago.Add(1, new KeyValuePair<string, object>("pasarela", "izipay"), new KeyValuePair<string, object>("resultado", tipo));
        return auditoria.RegistrarAsync(new Auditoria
        {
            Accion = AccionesAuditoria.PagoIzipayNotificado,
            Resultado = resultado,
            CuentaId = cuentaId,
            Entidad = nameof(SesionIzipay),
            EntidadId = transaccion,
            Detalle = System.Text.Json.JsonSerializer.Serialize(new { Motivo = motivo })
        }, cancellationToken);
    }
}