using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Sunat;

using Microsoft.Extensions.Logging;

namespace InvoiceSystemPE.Application.Lotes;

/// <summary>Envía RA/RC pendientes y consulta sus tickets. Lo invoca exclusivamente el Worker.</summary>
public interface IProcesadorLotesSunat
{
    Task ProcesarPendientesAsync(CancellationToken cancellationToken = default);
}

public sealed class ProcesadorLotesSunat(IRepositorioLotesSunat lotes, ICredencialesSunat credenciales,
    IGeneradorLotesXml generador, IServicioSunat sunat, TimeProvider reloj, ILogger<ProcesadorLotesSunat> logger) : IProcesadorLotesSunat
{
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

    private async Task ProcesarResumenAsync(ResumenDiario lote, CancellationToken cancellationToken)
    {
        var respuesta = await EjecutarAsync(lote.Empresa, lote.Estado, lote.Ticket, acceso => generador.GenerarFirmado(lote, lote.Empresa, acceso.Certificado), cancellationToken);
        if (respuesta is null) return;
        Actualizar(lote, respuesta.Value.Respuesta, respuesta.Value.EsConsulta);
        await lotes.GuardarCambiosAsync(cancellationToken);
    }

    private async Task ProcesarBajaAsync(ComunicacionBaja lote, CancellationToken cancellationToken)
    {
        var respuesta = await EjecutarAsync(lote.Empresa, lote.Estado, lote.Ticket, acceso => generador.GenerarFirmado(lote, lote.Empresa, acceso.Certificado), cancellationToken);
        if (respuesta is null) return;
        Actualizar(lote, respuesta.Value.Respuesta, respuesta.Value.EsConsulta);
        await lotes.GuardarCambiosAsync(cancellationToken);
    }

    private async Task<(RespuestaLoteSunat Respuesta, bool EsConsulta)?> EjecutarAsync(Empresa empresa, EstadoEnvioLote estado, string? ticket, Func<CredencialesSunat, DocumentoFirmado> crear, CancellationToken cancellationToken)
    {
        var acceso = await credenciales.ObtenerAsync(empresa, cancellationToken);
        if (acceso is null)
        {
            logger.LogWarning("Lote de empresa {Empresa} sin credenciales SUNAT.", empresa.Id);
            return (new RespuestaLoteSunat(ResultadoEnvio.NoRecibido, ticket, null, "Falta configurar el certificado digital y el usuario SOL de la empresa.", null, 0), false);
        }

        return estado == EstadoEnvioLote.Enviado && !string.IsNullOrWhiteSpace(ticket)
            ? (await sunat.ConsultarTicketAsync(empresa, ticket, acceso, cancellationToken), true)
            : (await sunat.EnviarLoteAsync(empresa, crear(acceso), acceso, cancellationToken), false);
    }

    private void Actualizar(ResumenDiario lote, RespuestaLoteSunat respuesta, bool consulta)
    {
        ActualizarComun(lote, respuesta, consulta, lote.Detalles.Select(x => x.Comprobante),
            (estado, ticket, codigo, mensaje, fechaEnvio, fechaRespuesta, intentos, proximo) =>
            { lote.Estado = estado; lote.Ticket = ticket; lote.SunatCodigo = codigo; lote.SunatMensaje = mensaje; lote.FechaEnvio = fechaEnvio; lote.FechaRespuesta = fechaRespuesta; lote.IntentosConsulta = intentos; lote.ProximoIntento = proximo; });
    }

    private void Actualizar(ComunicacionBaja lote, RespuestaLoteSunat respuesta, bool consulta)
    {
        ActualizarComun(lote, respuesta, consulta, lote.Detalles.Select(x => x.Comprobante),
            (estado, ticket, codigo, mensaje, fechaEnvio, fechaRespuesta, intentos, proximo) =>
            { lote.Estado = estado; lote.Ticket = ticket; lote.SunatCodigo = codigo; lote.SunatMensaje = mensaje; lote.FechaEnvio = fechaEnvio; lote.FechaRespuesta = fechaRespuesta; lote.IntentosConsulta = intentos; lote.ProximoIntento = proximo; });
    }

    private void ActualizarComun(object lote, RespuestaLoteSunat respuesta, bool consulta, IEnumerable<Comprobante> comprobantes,
        Action<EstadoEnvioLote, string?, string?, string?, DateTime?, DateTime?, int, DateTime?> aplicar)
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
            aplicar(EstadoEnvioLote.Enviado, ticket, respuesta.Codigo, mensaje, ahora, fechaRespuestaPrevia, intentos, ahora.AddMinutes(1));
            return;
        }
        var estado = respuesta.Resultado switch { ResultadoEnvio.Aceptado or ResultadoEnvio.AceptadoConObservaciones => EstadoEnvioLote.Aceptado, ResultadoEnvio.Rechazado or ResultadoEnvio.NoRecibido => EstadoEnvioLote.Rechazado, _ => EstadoEnvioLote.ErrorEnvio };
        DateTime? proximo = estado == EstadoEnvioLote.ErrorEnvio ? ahora.AddMinutes(Math.Min(30, Math.Max(1, intentos))) : null;
        aplicar(estado, ticket, respuesta.Codigo, mensaje, fechaEnvioPrevia, ahora, intentos, proximo);
        if (estado == EstadoEnvioLote.Aceptado) foreach (var comprobante in comprobantes) comprobante.Estado = EstadoComprobante.Anulado;
    }
}