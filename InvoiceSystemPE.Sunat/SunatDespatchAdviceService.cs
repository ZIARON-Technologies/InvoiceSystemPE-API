using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Sunat;
using InvoiceSystemPE.Sunat.Cdr;
using InvoiceSystemPE.Sunat.Packaging;
using Microsoft.Extensions.Options;
using System.Diagnostics;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;

namespace InvoiceSystemPE.Sunat;

/// <summary>Cliente REST configurable de GRE. Las URL y credenciales OAuth vienen de configuración segura.</summary>
public sealed class SunatDespatchAdviceService(HttpClient http, IOptions<SunatDespatchAdviceOptions> options) : ISunatDespatchAdviceService
{
    /// <summary>
    /// Envía la guía firmada al servicio REST de SUNAT (GRE) y espera su respuesta.
    /// </summary>
    /// <param name="company">Empresa emisora.</param>
    /// <param name="document">Guía firmada.</param>
    /// <param name="credentials">Credenciales SUNAT de la empresa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>La respuesta de SUNAT.</returns>
    public async Task<SunatResponse> SendAsync(Company company, SignedDocument document, SunatCredentials credentials, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(company);
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(credentials);

        var settings = options.Value;
        if (string.IsNullOrWhiteSpace(settings.SecurityUrl) || string.IsNullOrWhiteSpace(settings.ServiceUrl)
            || string.IsNullOrWhiteSpace(settings.TokenPath) || string.IsNullOrWhiteSpace(settings.SubmissionPath)
            || string.IsNullOrWhiteSpace(settings.Scope) || string.IsNullOrWhiteSpace(settings.CustomerId) || string.IsNullOrWhiteSpace(settings.SecretCustomer))
        {
            return new SunatResponse(SubmissionResult.NotReceived, null, AppResponseMessages.Sunat.Message038, null, [], null, 0);
        }

        var clock = Stopwatch.StartNew();
        try
        {
            var token = await GetTokenAsync(company, credentials, settings, cancellationToken);
            if (token is null)
            {
                return new SunatResponse(SubmissionResult.NotReceived, null, AppResponseMessages.Sunat.Message013, null, [], null, (int)clock.ElapsedMilliseconds);
            }

            var parts = document.FileName.Split('-');
            if (parts.Length != 4)
            {
                return new SunatResponse(SubmissionResult.NotReceived, null, AppResponseMessages.Sunat.Message039, null, [], null, (int)clock.ElapsedMilliseconds);
            }

            var path = settings.SubmissionPath.Replace("{ruc}", company.Ruc, StringComparison.Ordinal).Replace("{tipo}", parts[1], StringComparison.Ordinal).Replace("{serie}", parts[2], StringComparison.Ordinal).Replace("{numero}", parts[3], StringComparison.Ordinal);
            using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(new Uri(settings.ServiceUrl), path));
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            var zip = ZipFile.Compress(document.FileName + ".xml", document.Xml);
            request.Content = JsonContent.Create(new
            {
                file = new
                {
                    fileNom = document.FileName + ".zip",
                    arcGreZip = Convert.ToBase64String(zip),
                    hashZip = Convert.ToBase64String(SHA256.HashData(zip))
                }
            });
            using var response = await http.SendAsync(request, cancellationToken);
            var content = await response.Content.ReadAsByteArrayAsync(cancellationToken);
            var text = content.Length == 0 ? null : System.Text.Encoding.UTF8.GetString(content);
            if (response.IsSuccessStatusCode)
            {
                using var json = JsonDocument.Parse(text);
                var ticket = json.RootElement.TryGetProperty("numTicket", out var ticketNumber) ? ticketNumber.GetString() : null;
                return string.IsNullOrWhiteSpace(ticket)
                    ? new SunatResponse(SubmissionResult.TemporaryError, null, AppResponseMessages.Sunat.Message014, text, [], null, (int)clock.ElapsedMilliseconds)
                    : new SunatResponse(SubmissionResult.InProcess, ticket, AppResponseMessages.Sunat.Message015, text, [], null, (int)clock.ElapsedMilliseconds);
            }

            var (code, message) = ReadError(text, (int)response.StatusCode);
            var result = response.StatusCode is System.Net.HttpStatusCode.RequestTimeout or System.Net.HttpStatusCode.TooManyRequests or System.Net.HttpStatusCode.ServiceUnavailable
                || (int)response.StatusCode >= 500
                ? SubmissionResult.TemporaryError
                : SubmissionResult.Rejected;
            return new SunatResponse(result, code, message, text, [], null, (int)clock.ElapsedMilliseconds);
        }
        catch (HttpRequestException ex)
        {
            return new SunatResponse(SubmissionResult.TemporaryError, null, AppResponseMessages.Sunat.Message040, ex.Message, [], null, (int)clock.ElapsedMilliseconds);
        }
    }

    private async Task<string> GetTokenAsync(Company company, SunatCredentials credentials, SunatDespatchAdviceOptions settings, CancellationToken cancellationToken)
    {
        var tokenPath = settings.TokenPath.Replace("{clientId}", Uri.EscapeDataString(settings.CustomerId), StringComparison.Ordinal);
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(new Uri(settings.SecurityUrl), tokenPath));
        request.Content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "password",
            ["scope"] = settings.Scope,
            ["client_id"] = settings.CustomerId,
            ["client_secret"] = settings.SecretCustomer,
            ["username"] = company.Ruc + credentials.SolUser,
            ["password"] = credentials.SolPassword
        });
        using var response = await http.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
        return document.RootElement.TryGetProperty("access_token", out var token) ? token.GetString() : null;
    }

    /// <summary>Consulta el procesamiento y CDR de un ticket GRE.</summary>
#pragma warning disable S3776
    public async Task<SunatResponse> QueryAsync(Company company, string ticket, SunatCredentials credentials, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        var settings = options.Value;
        if (string.IsNullOrWhiteSpace(settings.SecurityUrl) || string.IsNullOrWhiteSpace(settings.ServiceUrl) || string.IsNullOrWhiteSpace(settings.CdrQueryPath))
        {
            return new SunatResponse(SubmissionResult.NotReceived, null, AppResponseMessages.Sunat.Message041, null, [], null, 0);
        }

        var clock = Stopwatch.StartNew();
        try
        {
            var token = await GetTokenAsync(company, credentials, settings, cancellationToken);
            if (token is null)
            {
                return new SunatResponse(SubmissionResult.NotReceived, null, AppResponseMessages.Sunat.Message016, null, [], null, (int)clock.ElapsedMilliseconds);
            }

            var path = settings.CdrQueryPath.Replace("{ticket}", Uri.EscapeDataString(ticket), StringComparison.Ordinal);
            using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(new Uri(settings.ServiceUrl), path));
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            using var response = await http.SendAsync(request, cancellationToken);
            var text = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var (errorCode, errorMessage) = ReadError(text, (int)response.StatusCode);
                var result = response.StatusCode is System.Net.HttpStatusCode.RequestTimeout or System.Net.HttpStatusCode.TooManyRequests or System.Net.HttpStatusCode.ServiceUnavailable || (int)response.StatusCode >= 500 ? SubmissionResult.TemporaryError : SubmissionResult.Rejected;
                return new SunatResponse(result, errorCode, errorMessage, text, [], null, (int)clock.ElapsedMilliseconds);
            }

            using var json = JsonDocument.Parse(text);
            var root = json.RootElement;
            var status = root.TryGetProperty("codRespuesta", out var code) ? code.GetString() : null;
            if (status == "98")
            {
                return new SunatResponse(SubmissionResult.InProcess, ticket, AppResponseMessages.Sunat.Message017, text, [], null, (int)clock.ElapsedMilliseconds);
            }

            var cdr = root.TryGetProperty("arcCdr", out var file) && !string.IsNullOrWhiteSpace(file.GetString()) ? Convert.FromBase64String(file.GetString()) : null;
            if (cdr is not null)
            {
                var (_, content) = ZipFile.ExtractXml(cdr) ?? throw new InvalidDataException(AppResponseMessages.TechnicalErrors.Message113);
                var receipt = CdrReader.Read(content);
                var cdrResult = SubmissionResult.Rejected;
                if (receipt.ResponseCode == 0)
                {
                    cdrResult = receipt.Observations.Count == 0 ? SubmissionResult.Accepted : SubmissionResult.AcceptedWithObservations;
                }

                return new SunatResponse(cdrResult, receipt.ResponseCode.ToString(System.Globalization.CultureInfo.InvariantCulture), receipt.Description, text, receipt.Observations, cdr, (int)clock.ElapsedMilliseconds, receipt.QrLink);
            }

            var message = root.TryGetProperty("error", out var errorGre) && errorGre.TryGetProperty("desError", out var description) ? description.GetString() : AppResponseMessages.ProviderMessages.GuideRejected;
            return new SunatResponse(SubmissionResult.Rejected, "99", message, text, [], cdr, (int)clock.ElapsedMilliseconds);
        }
        catch (HttpRequestException ex)
        {
            return new SunatResponse(SubmissionResult.TemporaryError, ticket, AppResponseMessages.Sunat.Message018, ex.Message, [], null, (int)clock.ElapsedMilliseconds);
        }
        catch (Exception ex) when (ex is FormatException or InvalidDataException or System.Xml.XmlException)
        {
            return new SunatResponse(SubmissionResult.TemporaryError, ticket, AppResponseMessages.Sunat.Message019, ex.Message, [], null, (int)clock.ElapsedMilliseconds);
        }
    }

    private static (string Code, string Message) ReadError(string content, int httpStatus)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return (httpStatus.ToString(System.Globalization.CultureInfo.InvariantCulture), string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.SunatTemplates.HttpError, httpStatus));
        }

        try
        {
            using var document = JsonDocument.Parse(content);
            var root = document.RootElement;
            var code = root.TryGetProperty("cod", out var cod) ? cod.GetString() : null;
            var message = root.TryGetProperty("msg", out var msg) ? msg.GetString() : null;
            return (code ?? httpStatus.ToString(System.Globalization.CultureInfo.InvariantCulture), message ?? AppResponseMessages.ProviderMessages.GuideRejected);
        }
        catch (JsonException)
        {
            return (httpStatus.ToString(System.Globalization.CultureInfo.InvariantCulture), AppResponseMessages.ProviderMessages.GuideRejected);
        }
    }
}