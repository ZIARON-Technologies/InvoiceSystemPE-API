using InvoiceSystemPE.Common;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Net.Http.Headers;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace InvoiceSystemPE.Sunat.Client;

/// <summary>
/// Respuesta cruda del servicio web: el resultado, una falla SOAP o un error de comunicación.
/// </summary>
/// <param name="Resultado">Elemento de respuesta de la operación (por ejemplo <c>sendBillResponse</c>), si la hubo.</param>
/// <param name="CodigoFalla">Código de SUNAT extraído de la falla SOAP (por ejemplo "0102"), si lo hubo.</param>
/// <param name="MensajeFalla">Texto de la falla SOAP (<c>faultstring</c> y detalle).</param>
/// <param name="ErrorComunicacion">Descripción del error de red o del tiempo agotado; <c>null</c> si SUNAT respondió.</param>
public sealed record RespuestaSoap(XElement Resultado, string CodigoFalla, string MensajeFalla, string ErrorComunicacion)
{
    /// <summary>
    /// Si SUNAT respondió con una falla SOAP.
    /// </summary>
    public bool EsFalla
    {
        get
        {
            return ErrorComunicacion is null && (CodigoFalla is not null || MensajeFalla is not null);
        }
    }

    /// <summary>
    /// Texto del primer elemento con ese nombre dentro del resultado (sin importar el espacio de nombres).
    /// </summary>
    /// <param name="elemento">Valor de entrada 'elemento'.</param>
    /// <returns>El resultado de la operación.</returns>
    public string Valor(string elemento)
    {
        return Resultado?.DescendantsAndSelf().FirstOrDefault(e => e.Name.LocalName == elemento)?.Value;
    }
}

/// <summary>
/// Cliente del servicio web SOAP de SUNAT (<c>billService</c>), sin depender de WCF. Arma el sobre SOAP 1.1 con la
/// cabecera WS-Security (UsernameToken con usuario <c>RUC+usuarioSOL</c> y clave en texto) y lee la respuesta.
/// Operaciones del Manual del programador:
/// <list type="bullet">
/// <item><c>sendBill</c>: envía un comprobante y devuelve el CDR (síncrono).</item>
/// <item><c>sendSummary</c>: envía un resumen diario o una comunicación de baja y devuelve un ticket (Etapa 3).</item>
/// <item><c>getStatus</c>: consulta un ticket y devuelve su estado y el CDR (Etapa 3).</item>
/// </list>
/// Nunca lanza por errores de red o de SUNAT: los devuelve en <see cref="RespuestaSoap"/>. La clave SOL no se
/// escribe en los logs.
/// </summary>
public sealed partial class ClienteSoapSunat(HttpClient http, IOptions<OpcionesSunat> opciones, ILogger<ClienteSoapSunat> logger)
{

    /// <summary>
    /// Almacena el estado asociado a Soap.
    /// </summary>
    private static readonly XNamespace Soap = "http://schemas.xmlsoap.org/soap/envelope/";

    /// <summary>
    /// Almacena el estado asociado a Servicio.
    /// </summary>
#pragma warning disable S5332
    private static readonly XNamespace Servicio = "http://service.sunat.gob.pe";
#pragma warning restore S5332

    /// <summary>
    /// Almacena el estado asociado a Wsse.
    /// </summary>
    private static readonly XNamespace Wsse = "http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-wssecurity-secext-1.0.xsd";

    /// <summary>
    /// Define el valor constante TipoClaveTexto.
    /// </summary>
    private const string TipoClaveTexto = "http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-username-token-profile-1.0#PasswordText";

    /// <summary>
    /// Almacena el estado asociado a Utf8SinBom.
    /// </summary>
    private static readonly UTF8Encoding Utf8SinBom = new(encoderShouldEmitUTF8Identifier: false);

    /// <summary>Envía un comprobante (ZIP en Base64). El resultado trae <c>applicationResponse</c> con el CDR.</summary>
    /// <param name="url">Dirección del servicio (beta, producción u OSE).</param>
    /// <param name="usuario">RUC seguido del usuario SOL (por ejemplo <c>20123456789MODDATOS</c>).</param>
    /// <param name="clave">Clave SOL.</param>
    /// <param name="nombreZip">Nombre del ZIP, con extensión.</param>
    /// <param name="zip">Contenido del ZIP.</param>
    /// <param name="cancellationToken">Cancela la espera.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<RespuestaSoap> SendBillAsync(string url, string usuario, string clave, string nombreZip, byte[] zip, CancellationToken cancellationToken = default)
    {
        return LlamarAsync(url, usuario, clave, "sendBill",
            [new XElement("fileName", nombreZip), new XElement("contentFile", Convert.ToBase64String(zip))], cancellationToken);
    }

    /// <summary>Envía un resumen o una comunicación de baja. El resultado trae <c>ticket</c>.</summary>
    /// <param name="url">Valor de entrada 'url'.</param>
    /// <param name="usuario">Valor de entrada 'usuario'.</param>
    /// <param name="clave">Valor de entrada 'clave'.</param>
    /// <param name="nombreZip">Valor de entrada 'nombreZip'.</param>
    /// <param name="zip">Valor de entrada 'zip'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<RespuestaSoap> SendSummaryAsync(string url, string usuario, string clave, string nombreZip, byte[] zip, CancellationToken cancellationToken = default)
    {
        return LlamarAsync(url, usuario, clave, "sendSummary",
            [new XElement("fileName", nombreZip), new XElement("contentFile", Convert.ToBase64String(zip))], cancellationToken);
    }

    /// <summary>Consulta un ticket. El resultado trae <c>statusCode</c> (0 listo, 98 en proceso, 99 con errores) y <c>content</c>.</summary>
    /// <param name="url">Valor de entrada 'url'.</param>
    /// <param name="usuario">Valor de entrada 'usuario'.</param>
    /// <param name="clave">Valor de entrada 'clave'.</param>
    /// <param name="ticket">Valor de entrada 'ticket'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<RespuestaSoap> GetStatusAsync(string url, string usuario, string clave, string ticket, CancellationToken cancellationToken = default)
    {
        return LlamarAsync(url, usuario, clave, "getStatus", [new XElement("ticket", ticket)], cancellationToken);
    }

    /// <summary>
    /// Consulta el CDR de un comprobante ya registrado (servicio disponible en producción).
    /// </summary>
    /// <param name="url">Valor de entrada 'url'.</param>
    /// <param name="usuario">Valor de entrada 'usuario'.</param>
    /// <param name="clave">Valor de entrada 'clave'.</param>
    /// <param name="ruc">Valor de entrada 'ruc'.</param>
    /// <param name="tipo">Valor de entrada 'tipo'.</param>
    /// <param name="serie">Valor de entrada 'serie'.</param>
    /// <param name="numero">Valor de entrada 'numero'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
#pragma warning disable S107
    public Task<RespuestaSoap> GetStatusCdrAsync(string url, string usuario, string clave, string ruc, string tipo, string serie, string numero, CancellationToken cancellationToken = default)
#pragma warning restore S107
    {
        return LlamarAsync(url, usuario, clave, "getStatusCdr", [new XElement("rucComprobante", ruc), new XElement("tipoComprobante", tipo), new XElement("serieComprobante", serie), new XElement("numeroComprobante", numero)], cancellationToken);
    }

    /// <summary>
    /// Arma el sobre SOAP con WS-Security (sirve también para las pruebas).
    /// </summary>
    /// <param name="usuario">Valor de entrada 'usuario'.</param>
    /// <param name="clave">Valor de entrada 'clave'.</param>
    /// <param name="operacion">Valor de entrada 'operacion'.</param>
    /// <param name="parametros">Valor de entrada 'parametros'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static XDocument ArmarSobre(string usuario, string clave, string operacion, IEnumerable<XElement> parametros)
    {
        return new(new XElement(Soap + "Envelope",
            new XAttribute(XNamespace.Xmlns + "soapenv", Soap),
            new XAttribute(XNamespace.Xmlns + "ser", Servicio),
            new XAttribute(XNamespace.Xmlns + "wsse", Wsse),
            new XElement(Soap + "Header",
                new XElement(Wsse + "Security",
                    new XElement(Wsse + "UsernameToken",
                        new XElement(Wsse + "Username", usuario),
                        new XElement(Wsse + "Password", new XAttribute("Type", TipoClaveTexto), clave)))),
            new XElement(Soap + "Body",
                // Los parámetros (fileName, contentFile, ticket) van sin espacio de nombres, como en el WSDL de SUNAT.
                new XElement(Servicio + operacion, parametros))));
    }

    /// <summary>
    /// Interpreta el cuerpo de la respuesta HTTP (también para las pruebas).
    /// </summary>
    /// <param name="cuerpo">Valor de entrada 'cuerpo'.</param>
    /// <param name="operacion">Valor de entrada 'operacion'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static RespuestaSoap LeerRespuesta(string cuerpo, string operacion)
    {
        XDocument documento;
        try
        {
            using var lector = XmlReader.Create(new StringReader(cuerpo), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
            documento = XDocument.Load(lector);
        }
        catch (XmlException)
        {
            return new RespuestaSoap(null, null, null, string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.SoapTemplates.InvalidXml, Recortar(cuerpo)));
        }

        var falla = documento.Descendants().FirstOrDefault(e => e.Name.LocalName == "Fault");
        if (falla is not null)
        {
            var codigo = falla.Elements().FirstOrDefault(e => e.Name.LocalName == "faultcode")?.Value ?? string.Empty;
            var texto = falla.Elements().FirstOrDefault(e => e.Name.LocalName == "faultstring")?.Value.Trim() ?? string.Empty;
            var detalle = falla.Elements().FirstOrDefault(e => e.Name.LocalName == "detail")?.Value.Trim();
            var mensaje = string.IsNullOrEmpty(detalle) || texto.Contains(detalle, StringComparison.Ordinal) ? texto : $"{texto} {detalle}".Trim();
            return new RespuestaSoap(null, ExtraerCodigo(codigo, texto), mensaje, null);
        }

        var resultado = documento.Descendants().FirstOrDefault(e => e.Name.LocalName == operacion + "Response");

        return resultado is null
            ? new RespuestaSoap(null, null, null, string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.SoapTemplates.MissingResponse, operacion))
            : new RespuestaSoap(resultado, null, null, null);
    }

    /// <summary>
    /// SUNAT pone el código en <c>faultcode</c> ("soap-env:Client.0102") o al inicio de <c>faultstring</c> ("0102 - …").
    /// </summary>
    /// <param name="faultcode">Valor de entrada 'faultcode'.</param>
    /// <param name="faultstring">Valor de entrada 'faultstring'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static string ExtraerCodigo(string faultcode, string faultstring)
    {
        var enCodigo = CodigoAlFinal().Match(faultcode);
        if (enCodigo.Success)
        {
            return enCodigo.Groups[1].Value.PadLeft(4, '0');
        }

        var enTexto = CodigoAlInicio().Match(faultstring);

        return enTexto.Success ? enTexto.Groups[1].Value.PadLeft(4, '0') : null;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="url">Valor de entrada 'url'.</param>
    /// <param name="usuario">Valor de entrada 'usuario'.</param>
    /// <param name="clave">Valor de entrada 'clave'.</param>
    /// <param name="operacion">Valor de entrada 'operacion'.</param>
    /// <param name="parametros">Valor de entrada 'parametros'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task<RespuestaSoap> LlamarAsync(string url, string usuario, string clave, string operacion, XElement[] parametros, CancellationToken cancellationToken)
    {
        var sobre = ArmarSobre(usuario, clave, operacion, parametros);
        using var contenido = new ByteArrayContent(Utf8SinBom.GetBytes(sobre.Declaration + sobre.ToString(SaveOptions.DisableFormatting)));
        contenido.Headers.ContentType = new MediaTypeHeaderValue("text/xml") { CharSet = "utf-8" };
        using var peticion = new HttpRequestMessage(HttpMethod.Post, url) { Content = contenido };
        peticion.Headers.Add("SOAPAction", $"\"urn:{operacion}\"");

        using var limite = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limite.CancelAfter(TimeSpan.FromSeconds(Math.Max(5, opciones.Value.SegundosEspera)));

        try
        {
            using var respuesta = await http.SendAsync(peticion, limite.Token);
            var cuerpo = await respuesta.Content.ReadAsStringAsync(limite.Token);

            // Las fallas SOAP llegan con HTTP 500 y un sobre válido: se leen igual.
            if (!respuesta.IsSuccessStatusCode && !cuerpo.Contains("Fault", StringComparison.Ordinal))
            {
                logger.LogWarning(AppResponseMessages.TechnicalLogs.Message029, (int)respuesta.StatusCode, operacion);
                return new RespuestaSoap(null, null, null, string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.SoapTemplates.HttpError, (int)respuesta.StatusCode, Recortar(cuerpo)));
            }

            var leida = LeerRespuesta(cuerpo, operacion);
            if (leida.EsFalla && logger.IsEnabled(LogLevel.Information))
            {
                logger.LogInformation(AppResponseMessages.TechnicalLogs.Message030, operacion, leida.CodigoFalla, leida.MensajeFalla);
            }

            return leida;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // Se omite la excepción completa para evitar datos de la solicitud en el registro.
#pragma warning disable S6667
            logger.LogWarning(AppResponseMessages.TechnicalLogs.Message031, operacion, opciones.Value.SegundosEspera);
#pragma warning restore S6667
            return new RespuestaSoap(null, null, null, string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.SoapTemplates.Timeout, opciones.Value.SegundosEspera));
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, AppResponseMessages.TechnicalLogs.Message032, operacion);
            return new RespuestaSoap(null, null, null, string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.SoapTemplates.ConnectionFailed, ex.Message));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="texto">Texto que se utilizará en la operación.</param>
    /// <returns>El resultado de la operación.</returns>
    private static string Recortar(string texto)
    {
        return texto.Length <= 300 ? texto : texto[..300] + "…";
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [GeneratedRegex(@"(\d{3,4})\s*$")]
    private static partial Regex CodigoAlFinal();

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [GeneratedRegex(@"^\s*(\d{3,4})\b")]
    private static partial Regex CodigoAlInicio();
}