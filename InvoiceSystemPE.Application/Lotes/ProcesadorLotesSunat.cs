using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Sunat;

using Microsoft.Extensions.Logging;

namespace InvoiceSystemPE.Application.Lotes;

/// <summary>
/// Envía RA/RC pendientes y consulta sus tickets. Lo invoca exclusivamente el Worker.
/// </summary>
public interface IProcesadorLotesSunat
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task ProcesarPendientesAsync(CancellationToken cancellationToken = default);
}

public sealed class ProcesadorLotesSunat(IRepositorioLotesSunat lotes, ICredencialesSunat credenciales,
    IGeneradorLotesXml generador, IServicioSunat sunat, TimeProvider reloj, ILogger<ProcesadorLotesSunat> logger) : IProcesadorLotesSunat
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task ProcesarPendientesAsync(CancellationToken cancellationToken = default)
    {
        var ahora = reloj.GetUtcNow().UtcDateTime;
        foreach (var resumen in await lotes.ListarResumenesPendientesAsync(ahora, 50, cancellationToken))
        {
            await ProcesarResumenAsync(resumen, cancellationToken);
        }

        foreach (var baja in await lotes.ListarBajasPendientesAsync(ahora, 50, cancellationToken))
        {
            await ProcesarBajaAsync(baja, cancellationToken);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="lote">Valor de entrada 'lote'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task ProcesarResumenAsync(ResumenDiario lote, CancellationToken cancellationToken)
    {
        var respuesta = await EjecutarAsync(lote.Empresa, lote.Estado, lote.Ticket, acceso => generador.GenerarFirmado(lote, lote.Empresa, acceso.Certificado), cancellationToken);
        if (respuesta is null)
        {
            return;
        }
        Actualizar(lote, respuesta.Value.Respuesta, respuesta.Value.EsConsulta);
        await lotes.GuardarCambiosAsync(cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="lote">Valor de entrada 'lote'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task ProcesarBajaAsync(ComunicacionBaja lote, CancellationToken cancellationToken)
    {
        var respuesta = await EjecutarAsync(lote.Empresa, lote.Estado, lote.Ticket, acceso => generador.GenerarFirmado(lote, lote.Empresa, acceso.Certificado), cancellationToken);
        if (respuesta is null)
        {
            return;
        }
        Actualizar(lote, respuesta.Value.Respuesta, respuesta.Value.EsConsulta);
        await lotes.GuardarCambiosAsync(cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="empresa">Valor de entrada 'empresa'.</param>
    /// <param name="estado">Valor de entrada 'estado'.</param>
    /// <param name="ticket">Valor de entrada 'ticket'.</param>
    /// <param name="crear">Valor de entrada 'crear'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task<(RespuestaLoteSunat Respuesta, bool EsConsulta)?> EjecutarAsync(Empresa empresa, EstadoEnvioLote estado, string ticket, Func<CredencialesSunat, DocumentoFirmado> crear, CancellationToken cancellationToken)
    {
        using var acceso = await credenciales.ObtenerAsync(empresa, cancellationToken);
        if (acceso is null)
        {
            logger.LogWarning(AppResponseMessages.TechnicalLogs.Message016, empresa.Id);
            return (new RespuestaLoteSunat(ResultadoEnvio.NoRecibido, ticket, null, AppResponseMessages.Availability.SunatCredentialsRequired, null, 0), false);
        }

        return estado == EstadoEnvioLote.Enviado && !string.IsNullOrWhiteSpace(ticket)
            ? (await sunat.ConsultarTicketAsync(empresa, ticket, acceso, cancellationToken), true)
            : (await sunat.EnviarLoteAsync(empresa, crear(acceso), acceso, cancellationToken), false);
    }

    /// <summary>
    /// Actualiza la información solicitada.
    /// </summary>
    /// <param name="lote">Valor de entrada 'lote'.</param>
    /// <param name="respuesta">Valor de entrada 'respuesta'.</param>
    /// <param name="consulta">Valor de entrada 'consulta'.</param>
    private void Actualizar(ResumenDiario lote, RespuestaLoteSunat respuesta, bool consulta)
    {
        ActualizarComun(lote, respuesta, consulta, lote.Detalles.Select(x => x.Comprobante),
            datos =>
            {
                lote.Estado = datos.Estado;
                lote.Ticket = datos.Ticket;
                lote.SunatCodigo = datos.Codigo;
                lote.SunatMensaje = datos.Mensaje;
                lote.FechaEnvio = datos.FechaEnvio;
                lote.FechaRespuesta = datos.FechaRespuesta;
                lote.IntentosConsulta = datos.Intentos;
                lote.ProximoIntento = datos.Proximo;
            });
    }

    /// <summary>
    /// Actualiza la información solicitada.
    /// </summary>
    /// <param name="lote">Valor de entrada 'lote'.</param>
    /// <param name="respuesta">Valor de entrada 'respuesta'.</param>
    /// <param name="consulta">Valor de entrada 'consulta'.</param>
    private void Actualizar(ComunicacionBaja lote, RespuestaLoteSunat respuesta, bool consulta)
    {
        ActualizarComun(lote, respuesta, consulta, lote.Detalles.Select(x => x.Comprobante),
            datos =>
            {
                lote.Estado = datos.Estado;
                lote.Ticket = datos.Ticket;
                lote.SunatCodigo = datos.Codigo;
                lote.SunatMensaje = datos.Mensaje;
                lote.FechaEnvio = datos.FechaEnvio;
                lote.FechaRespuesta = datos.FechaRespuesta;
                lote.IntentosConsulta = datos.Intentos;
                lote.ProximoIntento = datos.Proximo;
            });
    }

    /// <summary>
    /// Actualiza la información solicitada.
    /// </summary>
    /// <param name="lote">Valor de entrada 'lote'.</param>
    /// <param name="respuesta">Valor de entrada 'respuesta'.</param>
    /// <param name="consulta">Valor de entrada 'consulta'.</param>
    /// <param name="comprobantes">Valor de entrada 'comprobantes'.</param>
    /// <param name="aplicar">Valor de entrada 'aplicar'.</param>
    private void ActualizarComun(object lote, RespuestaLoteSunat respuesta, bool consulta, IEnumerable<Comprobante> comprobantes,
        Action<(EstadoEnvioLote Estado, string Ticket, string Codigo, string Mensaje, DateTime? FechaEnvio, DateTime? FechaRespuesta, int Intentos, DateTime? Proximo)> aplicar)
    {
        var (intentosPrevios, ticketPrevio, fechaEnvioPrevia, fechaRespuestaPrevia) = lote switch
        {
            ResumenDiario r => (r.IntentosConsulta, r.Ticket, r.FechaEnvio, r.FechaRespuesta),
            ComunicacionBaja b => (b.IntentosConsulta, b.Ticket, b.FechaEnvio, b.FechaRespuesta),
            _ => throw new ArgumentOutOfRangeException(nameof(lote))
        };
        var intentos = intentosPrevios + 1;
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var mensaje = respuesta.Mensaje.Length > 1000 ? respuesta.Mensaje[..1000] : respuesta.Mensaje;
        var ticket = ticketPrevio ?? respuesta.Ticket;
        if (!consulta && !string.IsNullOrWhiteSpace(respuesta.Ticket) && respuesta.Resultado == ResultadoEnvio.Aceptado)
        {
            aplicar((EstadoEnvioLote.Enviado, ticket, respuesta.Codigo, mensaje, ahora, fechaRespuestaPrevia, intentos, ahora.AddMinutes(1)));
            return;
        }
        var estado = respuesta.Resultado switch
        {
            ResultadoEnvio.Aceptado or ResultadoEnvio.AceptadoConObservaciones => EstadoEnvioLote.Aceptado,
            ResultadoEnvio.Rechazado or ResultadoEnvio.NoRecibido => EstadoEnvioLote.Rechazado,
            _ => EstadoEnvioLote.ErrorEnvio
        };
        DateTime? proximo = estado == EstadoEnvioLote.ErrorEnvio ? ahora.AddMinutes(Math.Min(30, Math.Max(1, intentos))) : null;
        if (estado == EstadoEnvioLote.Aceptado)
        {
            // El texto genérico de SUNAT habla de "entregar el comprobante": en un lote lo aceptado es la anulación.
            mensaje = AppResponseMessages.ProviderMessages.CancellationAccepted;
        }

        aplicar((estado, ticket, respuesta.Codigo, mensaje, fechaEnvioPrevia, ahora, intentos, proximo));
        if (estado == EstadoEnvioLote.Aceptado)
        {
            foreach (var comprobante in comprobantes)
            {
                comprobante.Estado = EstadoComprobante.Anulado;
            }
        }
    }
}