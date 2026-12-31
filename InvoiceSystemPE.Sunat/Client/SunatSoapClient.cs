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
/// Cliente del servicio web SOAP de SUNAT (<c>billService</c>), sin depender de WCF. Arma el sobre SOAP 1.1 con la
/// cabecera WS-Security (UsernameToken con usuario <c>RUC+usuarioSOL</c> y clave en texto) y lee la respuesta.
/// Operaciones del Manual del programador:
/// <list type="bullet">
/// <item><c>sendBill</c>: envía un comprobante y devuelve el CDR (síncrono).</item>
/// <item><c>sendSummary</c>: envía un resumen diario o una comunicación de baja y devuelve un ticket (Etapa 3).</item>
/// <item><c>getStatus</c>: consulta un ticket y devuelve su estado y el CDR (Etapa 3).</item>
/// </list>
/// Nunca lanza por errores de red o de SUNAT: los devuelve en <see cref="SoapResponse"/>. La clave SOL no se
/// escribe en los logs.
/// </summary>
public sealed partial class SunatSoapClient(HttpClient http, IOptions<SunatOptions> options, ILogger<SunatSoapClient> logger)
{

    /// <summary>
    /// Almacena el estado asociado a Soap.
    /// </summary>
    private static readonly XNamespace Soap = "http://schemas.xmlsoap.org/soap/envelope/";

    /// <summary>
    /// Almacena el estado asociado a Servicio.
    /// </summary>
#pragma warning disable S5332
    private static readonly XNamespace Service = "http://service.sunat.gob.pe";
#pragma warning restore S5332

    /// <summary>
    /// Almacena el estado asociado a Wsse.
    /// </summary>
    private static readonly XNamespace Wsse = "http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-wssecurity-secext-1.0.xsd";

    /// <summary>
    /// Define el valor constante PasswordTextType.
    /// </summary>
    private const string PasswordTextType = "http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-username-token-profile-1.0#PasswordText";

    /// <summary>
    /// Almacena el estado asociado a Utf8SinBom.
    /// </summary>
    private static readonly UTF8Encoding Utf8WithoutBom = new(encoderShouldEmitUTF8Identifier: false);

    /// <summary>Envía un comprobante (ZIP en Base64). El resultado trae <c>applicationResponse</c> con el CDR.</summary>
    /// <param name="url">Dirección del servicio (beta, producción u OSE).</param>
    /// <param name="user">RUC seguido del usuario SOL (por ejemplo <c>20123456789MODDATOS</c>).</param>
    /// <param name="password">Clave SOL.</param>
    /// <param name="zipName">Nombre del ZIP, con extensión.</param>
    /// <param name="zip">Contenido del ZIP.</param>
    /// <param name="cancellationToken">Cancela la espera.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<SoapResponse> SendBillAsync(string url, string user, string password, string zipName, byte[] zip, CancellationToken cancellationToken = default)
    {
        return CallAsync(url, user, password, "sendBill",
            [new XElement("fileName", zipName), new XElement("contentFile", Convert.ToBase64String(zip))], cancellationToken);
    }

    /// <summary>Envía un resumen o una comunicación de baja. El resultado trae <c>ticket</c>.</summary>
    /// <param name="url">Valor de entrada 'url'.</param>
    /// <param name="user">Valor de entrada 'user'.</param>
    /// <param name="password">Valor de entrada 'password'.</param>
    /// <param name="zipName">Valor de entrada 'zipName'.</param>
    /// <param name="zip">Valor de entrada 'zip'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<SoapResponse> SendSummaryAsync(string url, string user, string password, string zipName, byte[] zip, CancellationToken cancellationToken = default)
    {
        return CallAsync(url, user, password, "sendSummary",
            [new XElement("fileName", zipName), new XElement("contentFile", Convert.ToBase64String(zip))], cancellationToken);
    }

    /// <summary>Consulta un ticket. El resultado trae <c>statusCode</c> (0 listo, 98 en proceso, 99 con errores) y <c>content</c>.</summary>
    /// <param name="url">Valor de entrada 'url'.</param>
    /// <param name="user">Valor de entrada 'user'.</param>
    /// <param name="password">Valor de entrada 'password'.</param>
    /// <param name="ticket">Valor de entrada 'ticket'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<SoapResponse> GetStatusAsync(string url, string user, string password, string ticket, CancellationToken cancellationToken = default)
    {
        return CallAsync(url, user, password, "getStatus", [new XElement("ticket", ticket)], cancellationToken);
    }

    /// <summary>
    /// Consulta el CDR de un comprobante ya registrado (servicio disponible en producción).
    /// </summary>
    /// <param name="url">Valor de entrada 'url'.</param>
    /// <param name="user">Valor de entrada 'user'.</param>
    /// <param name="password">Valor de entrada 'password'.</param>
    /// <param name="ruc">Valor de entrada 'ruc'.</param>
    /// <param name="type">Valor de entrada 'type'.</param>
    /// <param name="series">Valor de entrada 'series'.</param>
    /// <param name="number">Valor de entrada 'number'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
#pragma warning disable S107
    public Task<SoapResponse> GetStatusCdrAsync(string url, string user, string password, string ruc, string type, string series, string number, CancellationToken cancellationToken = default)
#pragma warning restore S107
    {
        return CallAsync(url, user, password, "getStatusCdr", [new XElement("rucComprobante", ruc), new XElement("tipoComprobante", type), new XElement("serieComprobante", series), new XElement("numeroComprobante", number)], cancellationToken);
    }

    /// <summary>
    /// Arma el sobre SOAP con WS-Security (sirve también para las pruebas).
    /// </summary>
    /// <param name="user">Valor de entrada 'user'.</param>
    /// <param name="password">Valor de entrada 'password'.</param>
    /// <param name="operation">Valor de entrada 'operation'.</param>
    /// <param name="parameters">Valor de entrada 'parameters'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static XDocument BuildOver(string user, string password, string operation, IEnumerable<XElement> parameters)
    {
        return new(new XElement(Soap + "Envelope",
            new XAttribute(XNamespace.Xmlns + "soapenv", Soap),
            new XAttribute(XNamespace.Xmlns + "ser", Service),
            new XAttribute(XNamespace.Xmlns + "wsse", Wsse),
            new XElement(Soap + "Header",
                new XElement(Wsse + "Security",
                    new XElement(Wsse + "UsernameToken",
                        new XElement(Wsse + "Username", user),
                        new XElement(Wsse + "Password", new XAttribute("Type", PasswordTextType), password)))),
            new XElement(Soap + "Body",
                // Los parámetros (fileName, contentFile, ticket) van sin espacio de nombres, como en el WSDL de SUNAT.
                new XElement(Service + operation, parameters))));
    }

    /// <summary>
    /// Interpreta el cuerpo de la respuesta HTTP (también para las pruebas).
    /// </summary>
    /// <param name="body">Valor de entrada 'body'.</param>
    /// <param name="operation">Valor de entrada 'operation'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static SoapResponse ReadResponse(string body, string operation)
    {
        XDocument document;
        try
        {
            using var reader = XmlReader.Create(new StringReader(body), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
            document = XDocument.Load(reader);
        }
        catch (XmlException)
        {
            return new SoapResponse(null, null, null, string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.SoapTemplates.InvalidXml, Trim(body)));
        }

        var failure = document.Descendants().FirstOrDefault(e => e.Name.LocalName == "Fault");
        if (failure is not null)
        {
            var code = failure.Elements().FirstOrDefault(e => e.Name.LocalName == "faultcode")?.Value ?? string.Empty;
            var text = failure.Elements().FirstOrDefault(e => e.Name.LocalName == "faultstring")?.Value.Trim() ?? string.Empty;
            var detail = failure.Elements().FirstOrDefault(e => e.Name.LocalName == "detail")?.Value.Trim();
            var message = string.IsNullOrEmpty(detail) || text.Contains(detail, StringComparison.Ordinal) ? text : $"{text} {detail}".Trim();
            return new SoapResponse(null, ExtractCode(code, text), message, null);
        }

        var result = document.Descendants().FirstOrDefault(e => e.Name.LocalName == operation + "Response");

        return result is null
            ? new SoapResponse(null, null, null, string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.SoapTemplates.MissingResponse, operation))
            : new SoapResponse(result, null, null, null);
    }

    /// <summary>
    /// SUNAT pone el código en <c>faultcode</c> ("soap-env:Client.0102") o al inicio de <c>faultstring</c> ("0102 - …").
    /// </summary>
    /// <param name="faultcode">Valor de entrada 'faultcode'.</param>
    /// <param name="faultstring">Valor de entrada 'faultstring'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static string ExtractCode(string faultcode, string faultstring)
    {
        var inCode = CodeAtFinal().Match(faultcode);
        if (inCode.Success)
        {
            return inCode.Groups[1].Value.PadLeft(4, '0');
        }

        var inText = CodeAtStart().Match(faultstring);

        return inText.Success ? inText.Groups[1].Value.PadLeft(4, '0') : null;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="url">Valor de entrada 'url'.</param>
    /// <param name="user">Valor de entrada 'user'.</param>
    /// <param name="password">Valor de entrada 'password'.</param>
    /// <param name="operation">Valor de entrada 'operation'.</param>
    /// <param name="parameters">Valor de entrada 'parameters'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task<SoapResponse> CallAsync(string url, string user, string password, string operation, XElement[] parameters, CancellationToken cancellationToken)
    {
        var over = BuildOver(user, password, operation, parameters);
        using var content = new ByteArrayContent(Utf8WithoutBom.GetBytes(over.Declaration + over.ToString(SaveOptions.DisableFormatting)));
        content.Headers.ContentType = new MediaTypeHeaderValue("text/xml") { CharSet = "utf-8" };
        using var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = content };
        request.Headers.Add("SOAPAction", $"\"urn:{operation}\"");

        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(TimeSpan.FromSeconds(Math.Max(5, options.Value.WaitSeconds)));

        try
        {
            using var response = await http.SendAsync(request, limit.Token);
            var body = await response.Content.ReadAsStringAsync(limit.Token);

            // Las fallas SOAP llegan con HTTP 500 y un sobre válido: se leen igual.
            if (!response.IsSuccessStatusCode && !body.Contains("Fault", StringComparison.Ordinal))
            {
                logger.LogWarning(AppResponseMessages.TechnicalLogs.Message029, (int)response.StatusCode, operation);
                return new SoapResponse(null, null, null, string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.SoapTemplates.HttpError, (int)response.StatusCode, Trim(body)));
            }

            var read = ReadResponse(body, operation);
            if (read.IsFailure && logger.IsEnabled(LogLevel.Information))
            {
                logger.LogInformation(AppResponseMessages.TechnicalLogs.Message030, operation, read.FailureCode, read.FailureMessage);
            }

            return read;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // Se omite la excepción completa para evitar datos de la solicitud en el registro.
#pragma warning disable S6667
            logger.LogWarning(AppResponseMessages.TechnicalLogs.Message031, operation, options.Value.WaitSeconds);
#pragma warning restore S6667
            return new SoapResponse(null, null, null, string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.SoapTemplates.Timeout, options.Value.WaitSeconds));
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, AppResponseMessages.TechnicalLogs.Message032, operation);
            return new SoapResponse(null, null, null, string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.SoapTemplates.ConnectionFailed, ex.Message));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="text">Texto que se utilizará en la operación.</param>
    /// <returns>El resultado de la operación.</returns>
    private static string Trim(string text)
    {
        return text.Length <= 300 ? text : text[..300] + "…";
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [GeneratedRegex(@"(\d{3,4})\s*$")]
    private static partial Regex CodeAtFinal();

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [GeneratedRegex(@"^\s*(\d{3,4})\b")]
    private static partial Regex CodeAtStart();
}