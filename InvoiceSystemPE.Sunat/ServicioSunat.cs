using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Sunat;
using InvoiceSystemPE.Sunat.Cdr;
using InvoiceSystemPE.Sunat.Client;
using InvoiceSystemPE.Sunat.Errores;
using InvoiceSystemPE.Sunat.Packaging;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Diagnostics;

namespace InvoiceSystemPE.Sunat;

/// <summary>
/// Envía un comprobante firmado con <c>sendBill</c> y traduce la respuesta a <see cref="RespuestaSunat"/>:
/// <list type="number">
/// <item>Comprime el XML en un ZIP del mismo nombre.</item>
/// <item>Elige el servicio según la empresa: OSE, o SUNAT beta o producción.</item>
/// <item>Si SUNAT devuelve el CDR, lo lee: código 0 aceptado (con o sin observaciones), 2000–3999 rechazado.</item>
/// <item>Si devuelve una falla SOAP, la clasifica por su código (<see cref="CodigosRetornoSunat.Clasificar"/>).</item>
/// <item>Si no hay respuesta, es un error temporal: el Worker lo reintentará.</item>
/// </list>
/// </summary>
public sealed class ServicioSunat(ClienteSoapSunat cliente, IOptions<OpcionesSunat> opciones, ILogger<ServicioSunat> logger) : IServicioSunat
{
    /// <inheritdoc />
    /// <param name="empresa">Valor de entrada 'empresa'.</param>
    /// <param name="documento">Valor de entrada 'documento'.</param>
    /// <param name="credenciales">Valor de entrada 'credenciales'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<RespuestaSunat> EnviarComprobanteAsync(Empresa empresa, DocumentoFirmado documento, CredencialesSunat credenciales, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(empresa);
        ArgumentNullException.ThrowIfNull(documento);
        ArgumentNullException.ThrowIfNull(credenciales);

        var url = DireccionServicio(empresa);
        if (url is null)
        {
            return Respuesta(ResultadoEnvio.NoRecibido, null, "La empresa envía por OSE, pero no tiene configurada la dirección del servicio de la OSE.", null, 0);
        }

        var zip = ArchivoZip.Comprimir(documento.NombreArchivo + ".xml", documento.Xml);
        var reloj = Stopwatch.StartNew();
        var respuesta = await cliente.SendBillAsync(url, empresa.Ruc + credenciales.UsuarioSol, credenciales.ClaveSol, documento.NombreArchivo + ".zip", zip, cancellationToken);
        var duracion = (int)reloj.ElapsedMilliseconds;

        if (respuesta.ErrorComunicacion is not null)
        {
            return Respuesta(ResultadoEnvio.ErrorTemporal, null,
                "No pudimos comunicarnos con SUNAT. El comprobante quedó guardado y lo enviaremos de nuevo automáticamente.", respuesta.ErrorComunicacion, duracion);
        }

        if (respuesta.EsFalla)
        {
            var resultado = CodigosRetornoSunat.Clasificar(respuesta.CodigoFalla);
            return Respuesta(resultado, respuesta.CodigoFalla,
                CodigosRetornoSunat.MensajeParaUsuario(respuesta.CodigoFalla, respuesta.MensajeFalla), respuesta.MensajeFalla, duracion);
        }

        return LeerConstancia(respuesta.Valor("applicationResponse"), documento.NombreArchivo, duracion);
    }

    /// <inheritdoc />
    /// <param name="empresa">Valor de entrada 'empresa'.</param>
    /// <param name="documento">Valor de entrada 'documento'.</param>
    /// <param name="credenciales">Valor de entrada 'credenciales'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<RespuestaLoteSunat> EnviarLoteAsync(Empresa empresa, DocumentoFirmado documento, CredencialesSunat credenciales, CancellationToken cancellationToken = default)
    {
        var url = DireccionServicio(empresa);
        if (url is null)
        {
            return Lote(ResultadoEnvio.NoRecibido, null, null, "La empresa no tiene configurada la dirección SUNAT u OSE.", null, 0);
        }

        var reloj = Stopwatch.StartNew();
        var zip = ArchivoZip.Comprimir(documento.NombreArchivo + ".xml", documento.Xml);
        var respuesta = await cliente.SendSummaryAsync(url, empresa.Ruc + credenciales.UsuarioSol, credenciales.ClaveSol,
            documento.NombreArchivo + ".zip", zip, cancellationToken);
        var duracion = (int)reloj.ElapsedMilliseconds;
        if (respuesta.ErrorComunicacion is not null)
        {
            return Lote(ResultadoEnvio.ErrorTemporal, null, null, "No pudimos comunicarnos con SUNAT. Reintentaremos el lote.", null, duracion);
        }

        if (respuesta.EsFalla)
        {
            var resultado = CodigosRetornoSunat.Clasificar(respuesta.CodigoFalla);
            return Lote(resultado, null, respuesta.CodigoFalla, CodigosRetornoSunat.MensajeParaUsuario(respuesta.CodigoFalla, respuesta.MensajeFalla), null, duracion);
        }

        var ticket = respuesta.Valor("ticket");

        return string.IsNullOrWhiteSpace(ticket)
            ? Lote(ResultadoEnvio.ErrorTemporal, null, null, "SUNAT respondió sin ticket. Reintentaremos el lote.", null, duracion)
            : Lote(ResultadoEnvio.Aceptado, ticket, null, "SUNAT recibió el lote; estamos consultando su resultado.", null, duracion);
    }

    /// <inheritdoc />
    /// <param name="empresa">Valor de entrada 'empresa'.</param>
    /// <param name="ticket">Valor de entrada 'ticket'.</param>
    /// <param name="credenciales">Valor de entrada 'credenciales'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<RespuestaLoteSunat> ConsultarTicketAsync(Empresa empresa, string ticket, CredencialesSunat credenciales, CancellationToken cancellationToken = default)
    {
        var url = DireccionServicio(empresa);
        if (url is null)
        {
            return Lote(ResultadoEnvio.NoRecibido, ticket, null, "La empresa no tiene configurada la dirección SUNAT u OSE.", null, 0);
        }

        var reloj = Stopwatch.StartNew();
        var respuesta = await cliente.GetStatusAsync(url, empresa.Ruc + credenciales.UsuarioSol, credenciales.ClaveSol, ticket, cancellationToken);
        var duracion = (int)reloj.ElapsedMilliseconds;
        if (respuesta.ErrorComunicacion is not null)
        {
            return Lote(ResultadoEnvio.ErrorTemporal, ticket, null, "No pudimos consultar el ticket de SUNAT. Reintentaremos.", null, duracion);
        }

        var estado = respuesta.Valor("statusCode");
        if (estado == "98")
        {
            return Lote(ResultadoEnvio.ErrorTemporal, ticket, "98", "SUNAT aún está procesando el lote.", null, duracion);
        }

        if (estado == "99")
        {
            return Lote(ResultadoEnvio.Rechazado, ticket, "99", "SUNAT reportó errores al procesar el lote.", null, duracion);
        }

        var cdr = LeerConstancia(respuesta.Valor("content"), ticket, duracion);

        return Lote(cdr.Resultado, ticket, cdr.Codigo, cdr.Mensaje, cdr.Cdr, duracion);
    }

    /// <inheritdoc />
    /// <param name="empresa">Valor de entrada 'empresa'.</param>
    /// <param name="documento">Valor de entrada 'documento'.</param>
    /// <param name="credenciales">Valor de entrada 'credenciales'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<RespuestaSunat> ConsultarCdrAsync(Empresa empresa, DocumentoFirmado documento, CredencialesSunat credenciales, CancellationToken cancellationToken = default)
    {
        if (empresa.Ambiente != AmbienteSunat.Produccion)
        {
            return Respuesta(ResultadoEnvio.ErrorTemporal, "1033", "SUNAT indicó que el comprobante ya existe; en beta se volverá a consultar automáticamente.", null, 0);
        }

        var partes = documento.NombreArchivo.Split('-');
        if (partes.Length != 4)
        {
            return Respuesta(ResultadoEnvio.NoRecibido, null, "No se puede consultar el CDR porque el nombre del comprobante no es válido.", null, 0);
        }

        var url = DireccionServicio(empresa);
        if (url is null)
        {
            return Respuesta(ResultadoEnvio.NoRecibido, null, "La empresa no tiene configurada la dirección SUNAT u OSE.", null, 0);
        }

        var reloj = Stopwatch.StartNew();
        var respuesta = await cliente.GetStatusCdrAsync(url, empresa.Ruc + credenciales.UsuarioSol, credenciales.ClaveSol,
            partes[0], partes[1], partes[2], partes[3], cancellationToken);
        var duracion = (int)reloj.ElapsedMilliseconds;
        if (respuesta.ErrorComunicacion is not null)
        {
            return Respuesta(ResultadoEnvio.ErrorTemporal, "1033", "No pudimos consultar la constancia del comprobante ya registrado. Reintentaremos.", respuesta.ErrorComunicacion, duracion);
        }

        if (respuesta.EsFalla)
        {
            return Respuesta(CodigosRetornoSunat.Clasificar(respuesta.CodigoFalla), respuesta.CodigoFalla,
                CodigosRetornoSunat.MensajeParaUsuario(respuesta.CodigoFalla, respuesta.MensajeFalla), respuesta.MensajeFalla, duracion);
        }

        return LeerConstancia(respuesta.Valor("content"), documento.NombreArchivo, duracion);
    }

    /// <summary>
    /// Servicio al que se envía: el de la OSE, o el de SUNAT según el ambiente de la empresa.
    /// </summary>
    /// <param name="empresa">Valor de entrada 'empresa'.</param>
    /// <returns>El resultado de la operación.</returns>
    private string DireccionServicio(Empresa empresa)
    {
        return empresa.ModoEnvio switch
        {
            ModoEnvio.Ose => string.IsNullOrWhiteSpace(empresa.Credencial?.OseUrl) ? null : empresa.Credencial.OseUrl,
            _ => empresa.Ambiente == AmbienteSunat.Produccion ? opciones.Value.UrlProduccion : opciones.Value.UrlBeta
        };
    }

    /// <summary>
    /// Lee el CDR (ZIP en Base64) y decide si fue aceptado, observado o rechazado.
    /// </summary>
    /// <param name="base64">Valor de entrada 'base64'.</param>
    /// <param name="nombreArchivo">Valor de entrada 'nombreArchivo'.</param>
    /// <param name="duracion">Valor de entrada 'duracion'.</param>
    /// <returns>El resultado de la operación.</returns>
    private RespuestaSunat LeerConstancia(string base64, string nombreArchivo, int duracion)
    {
        if (string.IsNullOrWhiteSpace(base64))
        {
            return Respuesta(ResultadoEnvio.ErrorTemporal, null,
                "SUNAT respondió sin constancia de recepción. Lo volveremos a enviar automáticamente.", "applicationResponse vacío", duracion);
        }

        byte[] zip;
        ContenidoCdr cdr;
        try
        {
            zip = Convert.FromBase64String(base64);
            var (_, contenido) = ArchivoZip.ExtraerXml(zip) ?? throw new InvalidDataException("El ZIP de respuesta no trae el XML del CDR.");
            cdr = LectorCdr.Leer(contenido);
        }
        catch (Exception ex) when (ex is FormatException or InvalidDataException or System.Xml.XmlException)
        {
            logger.LogWarning(ex, "No se pudo leer el CDR de {Archivo}.", nombreArchivo);
            return Respuesta(ResultadoEnvio.ErrorTemporal, null,
                "No se pudo leer la constancia de SUNAT. Lo volveremos a enviar automáticamente.", ex.Message, duracion);
        }

        var codigo = cdr.CodigoRespuesta.ToString("0000", System.Globalization.CultureInfo.InvariantCulture);
        if (cdr.CodigoRespuesta == 0)
        {
            var observado = cdr.Observaciones.Count > 0;
            var mensaje = observado
                ? $"SUNAT aceptó el comprobante con {cdr.Observaciones.Count} observación(es). Es válido y puedes entregarlo; revisa las observaciones para evitarlas en los próximos."
                : "SUNAT aceptó el comprobante. Ya es válido y puedes entregarlo a tu cliente.";
            return new RespuestaSunat(observado ? ResultadoEnvio.AceptadoConObservaciones : ResultadoEnvio.Aceptado,
                "0", mensaje, cdr.Descripcion, cdr.Observaciones, zip, duracion);
        }

        var clasificado = CodigosRetornoSunat.Clasificar(codigo);

        return new RespuestaSunat(clasificado == ResultadoEnvio.AceptadoConObservaciones ? ResultadoEnvio.Rechazado : clasificado,
            codigo, CodigosRetornoSunat.MensajeParaUsuario(codigo, cdr.Descripcion), cdr.Descripcion, cdr.Observaciones, zip, duracion);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="resultado">Valor de entrada 'resultado'.</param>
    /// <param name="codigo">Valor de entrada 'codigo'.</param>
    /// <param name="mensaje">Valor de entrada 'mensaje'.</param>
    /// <param name="mensajeSunat">Valor de entrada 'mensajeSunat'.</param>
    /// <param name="duracion">Valor de entrada 'duracion'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static RespuestaSunat Respuesta(ResultadoEnvio resultado, string codigo, string mensaje, string mensajeSunat, int duracion)
    {
        return new(resultado, codigo, mensaje, mensajeSunat, [], null, duracion);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="resultado">Valor de entrada 'resultado'.</param>
    /// <param name="ticket">Valor de entrada 'ticket'.</param>
    /// <param name="codigo">Valor de entrada 'codigo'.</param>
    /// <param name="mensaje">Valor de entrada 'mensaje'.</param>
    /// <param name="cdr">Valor de entrada 'cdr'.</param>
    /// <param name="duracion">Valor de entrada 'duracion'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static RespuestaLoteSunat Lote(ResultadoEnvio resultado, string ticket, string codigo, string mensaje, byte[] cdr, int duracion)
    {
        return new(resultado, ticket, codigo, mensaje, cdr, duracion);
    }
}