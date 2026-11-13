using System.Diagnostics;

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

    /// <summary>Servicio al que se envía: el de la OSE, o el de SUNAT según el ambiente de la empresa.</summary>
    private string? DireccionServicio(Empresa empresa) => empresa.ModoEnvio switch
    {
        ModoEnvio.Ose => string.IsNullOrWhiteSpace(empresa.Credencial?.OseUrl) ? null : empresa.Credencial.OseUrl,
        _ => empresa.Ambiente == AmbienteSunat.Produccion ? opciones.Value.UrlProduccion : opciones.Value.UrlBeta
    };

    /// <summary>Lee el CDR (ZIP en Base64) y decide si fue aceptado, observado o rechazado.</summary>
    private RespuestaSunat LeerConstancia(string? base64, string nombreArchivo, int duracion)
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
            var xml = ArchivoZip.ExtraerXml(zip) ?? throw new InvalidDataException("El ZIP de respuesta no trae el XML del CDR.");
            cdr = LectorCdr.Leer(xml.Contenido);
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

    private static RespuestaSunat Respuesta(ResultadoEnvio resultado, string? codigo, string mensaje, string? mensajeSunat, int duracion) =>
        new(resultado, codigo, mensaje, mensajeSunat, [], null, duracion);
}