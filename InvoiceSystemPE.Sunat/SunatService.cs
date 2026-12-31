using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Sunat;
using InvoiceSystemPE.Sunat.Cdr;
using InvoiceSystemPE.Sunat.Client;
using InvoiceSystemPE.Sunat.Errors;
using InvoiceSystemPE.Sunat.Packaging;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Diagnostics;

namespace InvoiceSystemPE.Sunat;

/// <summary>
/// Envía un comprobante firmado con <c>sendBill</c> y traduce la respuesta a <see cref="SunatResponse"/>:
/// <list type="number">
/// <item>Comprime el XML en un ZIP del mismo nombre.</item>
/// <item>Elige el servicio según la empresa: OSE, o SUNAT beta o producción.</item>
/// <item>Si SUNAT devuelve el CDR, lo lee: código 0 aceptado (con o sin observaciones), 2000–3999 rechazado.</item>
/// <item>Si devuelve una falla SOAP, la clasifica por su código (<see cref="SunatResponseCodes.Classify"/>).</item>
/// <item>Si no hay respuesta, es un error temporal: el Worker lo reintentará.</item>
/// </list>
/// </summary>
public sealed class SunatService(SunatSoapClient client, ISunatResponseCodeRepository responseCodes, IOptions<SunatOptions> options, ILogger<SunatService> logger) : ISunatService
{
    /// <summary>
    /// Comprime el XML firmado, lo envía con <c>sendBill</c> al ambiente de la empresa (beta o producción) e
    /// interpreta la respuesta: CDR, rechazo o error. Nunca lanza por errores de SUNAT ni de red: los devuelve en
    /// <see cref="SunatResponse.Result"/>.
    /// </summary>
    /// <param name="company">Empresa emisora: define el RUC, el ambiente y, si envía por OSE, su dirección.</param>
    /// <param name="document">XML firmado y su nombre de archivo.</param>
    /// <param name="credentials">Usuario y clave SOL de la empresa.</param>
    /// <param name="cancellationToken">Cancela la espera de la respuesta.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<SunatResponse> SendDocumentAsync(Company company, SignedDocument document, SunatCredentials credentials, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(company);
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(credentials);

        var url = ServiceAddress(company);
        if (url is null)
        {
            return Response(SubmissionResult.NotReceived, null, AppResponseMessages.Sunat.Message001, null, 0);
        }

        var zip = ZipFile.Compress(document.FileName + ".xml", document.Xml);
        var clock = Stopwatch.StartNew();
        var response = await client.SendBillAsync(url, company.Ruc + credentials.SolUser, credentials.SolPassword, document.FileName + ".zip", zip, cancellationToken);
        var duration = (int)clock.ElapsedMilliseconds;

        if (response.CommunicationError is not null)
        {
            return Response(SubmissionResult.TemporaryError, null,
                AppResponseMessages.Sunat.Message002, response.CommunicationError, duration);
        }

        if (response.IsFailure)
        {
            var result = SunatResponseCodes.Classify(response.FailureCode);
            return Response(result, response.FailureCode,
                await UserMessageAsync(response.FailureCode, response.FailureMessage, cancellationToken), response.FailureMessage, duration);
        }

        return await ReadReceiptAsync(response.Value("applicationResponse"), document.FileName, duration, cancellationToken);
    }

    /// <summary>
    /// Envía un lote RA o RC y devuelve el ticket de SUNAT.
    /// </summary>
    /// <param name="company">Valor de entrada 'company'.</param>
    /// <param name="document">Valor de entrada 'document'.</param>
    /// <param name="credentials">Valor de entrada 'credentials'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<SunatBatchResponse> SendBatchAsync(Company company, SignedDocument document, SunatCredentials credentials, CancellationToken cancellationToken = default)
    {
        var url = ServiceAddress(company);
        if (url is null)
        {
            return Batch(SubmissionResult.NotReceived, null, null, AppResponseMessages.Sunat.Message003, null, 0);
        }

        var clock = Stopwatch.StartNew();
        var zip = ZipFile.Compress(document.FileName + ".xml", document.Xml);
        var response = await client.SendSummaryAsync(url, company.Ruc + credentials.SolUser, credentials.SolPassword,
            document.FileName + ".zip", zip, cancellationToken);
        var duration = (int)clock.ElapsedMilliseconds;
        if (response.CommunicationError is not null)
        {
            return Batch(SubmissionResult.TemporaryError, null, null, AppResponseMessages.Sunat.Message035, null, duration);
        }

        if (response.IsFailure)
        {
            var result = SunatResponseCodes.Classify(response.FailureCode);
            return Batch(result, null, response.FailureCode, await UserMessageAsync(response.FailureCode, response.FailureMessage, cancellationToken), null, duration);
        }

        var ticket = response.Value("ticket");

        return string.IsNullOrWhiteSpace(ticket)
            ? Batch(SubmissionResult.TemporaryError, null, null, AppResponseMessages.Sunat.Message004, null, duration)
            : Batch(SubmissionResult.Accepted, ticket, null, AppResponseMessages.Sunat.Message005, null, duration);
    }

    /// <summary>
    /// Consulta el ticket de un lote RA o RC.
    /// </summary>
    /// <param name="company">Valor de entrada 'company'.</param>
    /// <param name="ticket">Valor de entrada 'ticket'.</param>
    /// <param name="credentials">Valor de entrada 'credentials'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<SunatBatchResponse> QueryTicketAsync(Company company, string ticket, SunatCredentials credentials, CancellationToken cancellationToken = default)
    {
        var url = ServiceAddress(company);
        if (url is null)
        {
            return Batch(SubmissionResult.NotReceived, ticket, null, AppResponseMessages.Sunat.Message003, null, 0);
        }

        var clock = Stopwatch.StartNew();
        var response = await client.GetStatusAsync(url, company.Ruc + credentials.SolUser, credentials.SolPassword, ticket, cancellationToken);
        var duration = (int)clock.ElapsedMilliseconds;
        if (response.CommunicationError is not null)
        {
            return Batch(SubmissionResult.TemporaryError, ticket, null, AppResponseMessages.Sunat.Message036, null, duration);
        }

        var status = response.Value("statusCode");
        if (status == "98")
        {
            return Batch(SubmissionResult.TemporaryError, ticket, "98", AppResponseMessages.Sunat.Message006, null, duration);
        }

        if (status == "99")
        {
            return Batch(SubmissionResult.Rejected, ticket, "99", AppResponseMessages.Sunat.Message007, null, duration);
        }

        var cdr = await ReadReceiptAsync(response.Value("content"), ticket, duration, cancellationToken);

        return Batch(cdr.Result, ticket, cdr.Code, cdr.Message, cdr.Cdr, duration);
    }

    /// <summary>
    /// Consulta el CDR de un comprobante previamente registrado (caso SUNAT 1033, solo producción).
    /// </summary>
    /// <param name="company">Valor de entrada 'company'.</param>
    /// <param name="document">Valor de entrada 'document'.</param>
    /// <param name="credentials">Valor de entrada 'credentials'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<SunatResponse> QueryCdrAsync(Company company, SignedDocument document, SunatCredentials credentials, CancellationToken cancellationToken = default)
    {
        if (company.Environment != SunatEnvironment.Production)
        {
            return Response(SubmissionResult.TemporaryError, "1033", AppResponseMessages.Sunat.Message008, null, 0);
        }

        var parts = document.FileName.Split('-');
        if (parts.Length != 4)
        {
            return Response(SubmissionResult.NotReceived, null, AppResponseMessages.Sunat.Message009, null, 0);
        }

        var url = ServiceAddress(company);
        if (url is null)
        {
            return Response(SubmissionResult.NotReceived, null, AppResponseMessages.Sunat.Message003, null, 0);
        }

        var clock = Stopwatch.StartNew();
        var response = await client.GetStatusCdrAsync(url, company.Ruc + credentials.SolUser, credentials.SolPassword,
            parts[0], parts[1], parts[2], parts[3], cancellationToken);
        var duration = (int)clock.ElapsedMilliseconds;
        if (response.CommunicationError is not null)
        {
            return Response(SubmissionResult.TemporaryError, "1033", AppResponseMessages.Sunat.Message037, response.CommunicationError, duration);
        }

        if (response.IsFailure)
        {
            return Response(SunatResponseCodes.Classify(response.FailureCode), response.FailureCode,
                await UserMessageAsync(response.FailureCode, response.FailureMessage, cancellationToken), response.FailureMessage, duration);
        }

        return await ReadReceiptAsync(response.Value("content"), document.FileName, duration, cancellationToken);
    }

    /// <summary>
    /// Servicio al que se envía: el de la OSE, o el de SUNAT según el ambiente de la empresa.
    /// </summary>
    /// <param name="company">Valor de entrada 'company'.</param>
    /// <returns>El resultado de la operación.</returns>
    private string ServiceAddress(Company company)
    {
        return company.SubmissionMode switch
        {
            SubmissionMode.Ose => string.IsNullOrWhiteSpace(company.Credential?.OseUrl) ? null : company.Credential.OseUrl,
            _ => company.Environment == SunatEnvironment.Production ? options.Value.ProductionUrl : options.Value.UrlBeta
        };
    }

    /// <summary>
    /// Lee el CDR (ZIP en Base64) y decide si fue aceptado, observado o rechazado.
    /// </summary>
    /// <param name="base64">Valor de entrada 'base64'.</param>
    /// <param name="fileName">Valor de entrada 'fileName'.</param>
    /// <param name="duration">Valor de entrada 'duration'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task<SunatResponse> ReadReceiptAsync(string base64, string fileName, int duration, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(base64))
        {
            return Response(SubmissionResult.TemporaryError, null,
                AppResponseMessages.Sunat.Message010, AppResponseMessages.Sunat.Message011, duration);
        }

        byte[] zip;
        CdrContent cdr;
        try
        {
            zip = Convert.FromBase64String(base64);
            var (_, content) = ZipFile.ExtractXml(zip) ?? throw new InvalidDataException(AppResponseMessages.TechnicalErrors.Message114);
            cdr = CdrReader.Read(content);
        }
        catch (Exception ex) when (ex is FormatException or InvalidDataException or System.Xml.XmlException)
        {
            logger.LogWarning(ex, AppResponseMessages.TechnicalLogs.Message033, fileName);
            return Response(SubmissionResult.TemporaryError, null,
                AppResponseMessages.Sunat.Message012, ex.Message, duration);
        }

        var code = cdr.ResponseCode.ToString("0000", System.Globalization.CultureInfo.InvariantCulture);
        if (cdr.ResponseCode == 0)
        {
            var observed = cdr.Observations.Count > 0;
            var message = observed
                ? string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.SunatTemplates.AcceptedWithObservations, cdr.Observations.Count)
                : AppResponseMessages.ProviderMessages.DocumentAccepted;
            return new SunatResponse(observed ? SubmissionResult.AcceptedWithObservations : SubmissionResult.Accepted,
                "0", message, cdr.Description, cdr.Observations, zip, duration);
        }

        var classified = SunatResponseCodes.Classify(code);

        return new SunatResponse(classified == SubmissionResult.AcceptedWithObservations ? SubmissionResult.Rejected : classified,
            code, await UserMessageAsync(code, cdr.Description, cancellationToken), cdr.Description, cdr.Observations, zip, duration);
    }

    /// <summary>
    /// Mensaje para el usuario con la descripción oficial del código tomada de la tabla de códigos de retorno.
    /// </summary>
    /// <param name="code">Código que devolvió SUNAT.</param>
    /// <param name="responseText">Texto que vino en la respuesta.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El mensaje para el usuario.</returns>
    private async Task<string> UserMessageAsync(string code, string responseText, CancellationToken cancellationToken)
    {
        var normalized = SunatResponseCodes.Normalize(code);
        var description = normalized is null ? null : await responseCodes.GetDescriptionAsync(normalized, cancellationToken);

        return SunatResponseCodes.MessageForUser(code, description, responseText);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="result">Valor de entrada 'result'.</param>
    /// <param name="code">Valor de entrada 'code'.</param>
    /// <param name="message">Valor de entrada 'message'.</param>
    /// <param name="sunatMessage">Valor de entrada 'sunatMessage'.</param>
    /// <param name="duration">Valor de entrada 'duration'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static SunatResponse Response(SubmissionResult result, string code, string message, string sunatMessage, int duration)
    {
        return new(result, code, message, sunatMessage, [], null, duration);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="result">Valor de entrada 'result'.</param>
    /// <param name="ticket">Valor de entrada 'ticket'.</param>
    /// <param name="code">Valor de entrada 'code'.</param>
    /// <param name="message">Valor de entrada 'message'.</param>
    /// <param name="cdr">Valor de entrada 'cdr'.</param>
    /// <param name="duration">Valor de entrada 'duration'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static SunatBatchResponse Batch(SubmissionResult result, string ticket, string code, string message, byte[] cdr, int duration)
    {
        return new(result, ticket, code, message, cdr, duration);
    }
}