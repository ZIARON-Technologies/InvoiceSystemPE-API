using InvoiceSystemPE.Application.Webhooks;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Sunat;
using Microsoft.Extensions.Logging;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

namespace InvoiceSystemPE.Application.Documents;

/// <summary>
/// Envía a SUNAT los comprobantes ya firmados y guarda su resultado. Lo usan la API y el Worker.
/// </summary>
/// <remarks>
/// Pasos:
/// <list type="number">
/// <item>Marca el comprobante como "Enviado" y suma un intento. Si otro proceso lo cambió a la vez (control de
/// concurrencia con <c>RowVersion</c>), se detiene: así la API y el Worker nunca lo envían dos veces.</item>
/// <item>Obtiene las credenciales de la empresa y el XML firmado (si el archivo no está, lo vuelve a generar: sale
/// idéntico).</item>
/// <item>Envía y guarda el CDR, el estado, el mensaje y una línea en la bitácora <see cref="SunatSubmission"/>.</item>
/// <item>Si fue un error temporal, programa el siguiente intento con espera creciente
/// (<see cref="IssuanceOptions.MinutesBetweenAttempts"/>).</item>
/// </list>
/// </remarks>
[SuppressMessage("SonarAnalyzer.CSharp", "S107", Justification = "Constructor receives cohesive authentication dependencies through dependency injection.")]
public sealed class DocumentSubmitter(
    IDocumentRepository documentRepository,
    ISunatCredentials credentials,
    IXmlGenerator generator,
    ISunatService sunat,
    IFileStorage storage,
    IssuanceOptions options,
    TimeProvider clock,
    ILogger<DocumentSubmitter> logger,
    IWebhookPublisher webhooks) : IDocumentSubmitter
{

    /// <summary>
    /// Define el valor constante MessageLong.
    /// </summary>
    private const int MessageLong = 1000;

    /// <summary>
    /// Almacena el estado asociado a Json.
    /// </summary>
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// Estados desde los que se puede enviar: pendiente, con error o con el envío interrumpido.
    /// </summary>
    private static readonly DocumentStatus[] BySend = [DocumentStatus.SubmissionPending, DocumentStatus.SubmissionError, DocumentStatus.Sent];

    /// <summary>
    /// Envía el comprobante y actualiza su estado, su mensaje y su constancia. Devuelve la respuesta de SUNAT, o
    /// <c>null</c> si el comprobante no existe, ya no está por enviar, u otro proceso lo está enviando en este momento.
    /// </summary>
    /// <param name="publicId">Comprobante a enviar.</param>
    /// <param name="manual">
    /// Si lo pidió una persona ("Reenviar"): también envía los que quedaron con error sin reintento automático.
    /// </param>
    /// <param name="cancellationToken">Cancela la espera de SUNAT.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<SunatResponse> SendAsync(Guid publicId, bool manual = false, CancellationToken cancellationToken = default)
    {
        var document = await documentRepository.GetForSendAsync(publicId, cancellationToken);
        if (document is null || !BySend.Contains(document.Status)
            || (!manual && document.Status == DocumentStatus.SubmissionError && document.NextAttemptAt is null))
        {
            return null;
        }

        var company = document.Company;

        // 1. Se "toma" el comprobante. Si otro proceso lo tomó primero, RowVersion ya cambió y no se guarda nada.
        document.Status = DocumentStatus.Sent;
        document.SubmissionDate = clock.GetUtcNow().UtcDateTime;
        document.SubmissionAttempts++;
        document.NextAttemptAt = null;
        if (!await documentRepository.SaveChangesAsync(cancellationToken))
        {
            if (logger.IsEnabled(LogLevel.Information))
            {
                logger.LogInformation(AppResponseMessages.TechnicalLogs.Message011, publicId);
            }
            return null;
        }

        // 2. Credenciales y XML firmado.
        using var access = await credentials.GetAsync(company, cancellationToken);
        if (access is null)
        {
            var withoutCredentials = new SunatResponse(SubmissionResult.NotReceived, null,
                AppResponseMessages.AdditionalMessages.MissingSunatCredentials, null, [], null, 0);
            await RegisterAsync(document, withoutCredentials, cancellationToken);
            return withoutCredentials;
        }

        var signedDocument = await GetXmlAsync(document, company, access, cancellationToken);

        // 3. Envío.
        var response = await sunat.SendDocumentAsync(company, signedDocument, access, cancellationToken);
        // 1033 significa que SUNAT ya registró el comprobante, normalmente tras perderse la respuesta anterior.
        // En producción se consulta el CDR en vez de reenviarlo y duplicar el intento.
        if (response.Code == "1033")
        {
            response = await sunat.QueryCdrAsync(company, signedDocument, access, cancellationToken);
        }
        if (response.Cdr is not null)
        {
            // Si no se puede guardar el CDR, igual se registra lo que respondió SUNAT (el estado es lo importante).
            var cdrPath = DocumentFiles.CdrPath(document, company.Ruc);
            try
            {
                await storage.SaveAsync(cdrPath, response.Cdr, cancellationToken);
                document.CdrPath = cdrPath;
            }
            catch (IOException ex)
            {
                logger.LogError(ex, AppResponseMessages.TechnicalLogs.Message012, signedDocument.FileName);
            }
        }

        await RegisterAsync(document, response, cancellationToken);
        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation(AppResponseMessages.TechnicalLogs.Message013,
                signedDocument.FileName, response.Result, response.Code, response.DurationMs);
        }

        return response;
    }

    /// <summary>
    /// Lee el XML firmado del almacenamiento. Si no está (por ejemplo, falló el guardado después de emitir), lo vuelve
    /// a generar con los datos guardados: el contenido y el hash salen iguales.
    /// </summary>
    /// <param name="document">Valor de entrada 'document'.</param>
    /// <param name="company">Valor de entrada 'company'.</param>
    /// <param name="access">Valor de entrada 'access'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task<SignedDocument> GetXmlAsync(Document document, Company company, SunatCredentials access, CancellationToken cancellationToken)
    {
        var name = DocumentFiles.Name(document, company.Ruc);
        var path = document.XmlPath ?? DocumentFiles.XmlPath(document, company.Ruc);
        var saved = await storage.ReadAsync(path, cancellationToken);
        if (saved is not null)
        {
            return new SignedDocument(name, saved, document.HashCode ?? string.Empty);
        }

        logger.LogWarning(AppResponseMessages.TechnicalLogs.Message014, name);
        var signedDocument = generator.GenerateSigned(document, company, access.Certificate);
        await storage.SaveAsync(path, signedDocument.Xml, cancellationToken);
        document.XmlPath = path;
        document.HashCode ??= signedDocument.Hash;

        return signedDocument;
    }

    /// <summary>
    /// Pasa la respuesta al comprobante, programa el reintento si corresponde y escribe la bitácora.
    /// </summary>
    /// <param name="document">Valor de entrada 'document'.</param>
    /// <param name="response">Valor de entrada 'response'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task RegisterAsync(Document document, SunatResponse response, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        document.SunatCode = response.Code;
        document.SunatMessage = Trim(response.Message);
        document.NextAttemptAt = null;

        switch (response.Result)
        {
            case SubmissionResult.Accepted:
            case SubmissionResult.AcceptedWithObservations:
                document.Status = response.Result == SubmissionResult.Accepted
                    ? DocumentStatus.Accepted
                    : DocumentStatus.AcceptedWithObservations;
                document.ResponseDate = now;
                document.SunatObservations = response.Observations.Count == 0 ? null : JsonSerializer.Serialize(response.Observations, Json);
                break;

            case SubmissionResult.Rejected:
                document.Status = DocumentStatus.Rejected;
                document.ResponseDate = now;
                break;

            case SubmissionResult.NotReceived:
                // Hay que corregir algo (credenciales, datos): reintentar sin cambios daría el mismo error.
                document.Status = DocumentStatus.SubmissionError;
                break;

            default:
                document.Status = DocumentStatus.SubmissionError;
                if (document.SubmissionAttempts < options.MaxAttempts)
                {
                    document.NextAttemptAt = now + options.WaitBeforeOf(document.SubmissionAttempts);
                }
                else
                {
                    document.SunatMessage = Trim(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.AdditionalMessages.RetriesExhausted, response.Message));
                }

                break;
        }

        documentRepository.RegisterSubmission(new SunatSubmission
        {
            CompanyId = document.CompanyId,
            DocumentId = document.Id,
            Operation = SunatOperation.SendBill,
            Date = now,
            Successful = response.Result is SubmissionResult.Accepted or SubmissionResult.AcceptedWithObservations or SubmissionResult.Rejected,
            Code = response.Code,
            Message = Trim(response.SunatMessage ?? response.Message),
            DurationMs = response.DurationMs
        });

        if (!await documentRepository.SaveChangesAsync(cancellationToken))
        {
            logger.LogWarning(AppResponseMessages.TechnicalLogs.Message015, document.PublicId);
        }

        await webhooks.PublishDocumentStatusAsync(document.CompanyId, document.PublicId, document.Status.ToString(), document.SunatCode, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="text">Texto que se utilizará en la operación.</param>
    /// <returns>El resultado de la operación.</returns>
    private static string Trim(string text)
    {
        return text is null || text.Length <= MessageLong ? text : text[..(MessageLong - 1)] + "…";
    }
}