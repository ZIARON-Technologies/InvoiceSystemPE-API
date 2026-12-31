using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Sunat;

using Microsoft.Extensions.Logging;

namespace InvoiceSystemPE.Application.Batches;

/// <summary>
/// Implementación de <see cref="ISunatBatchService"/>: genera, firma, envía y consulta los lotes de SUNAT.
/// </summary>
public sealed class SunatBatchProcessor(ISunatBatchRepository sunatBatchRepository, ISunatCredentials credentials,
    IBatchXmlGenerator generator, ISunatService sunat, TimeProvider clock, ILogger<SunatBatchProcessor> logger) : ISunatBatchProcessor
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task ProcessPendingAsync(CancellationToken cancellationToken = default)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        foreach (var summary in await sunatBatchRepository.ListPendingSummariesAsync(now, 50, cancellationToken))
        {
            await ProcessSummaryAsync(summary, cancellationToken);
        }

        foreach (var voiding in await sunatBatchRepository.ListPendingVoidingsAsync(now, 50, cancellationToken))
        {
            await ProcessVoidingAsync(voiding, cancellationToken);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="batch">Valor de entrada 'batch'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task ProcessSummaryAsync(DailySummary batch, CancellationToken cancellationToken)
    {
        var response = await RunAsync(batch.Company, batch.Status, batch.Ticket, access => generator.GenerateSigned(batch, batch.Company, access.Certificate), cancellationToken);
        if (response is null)
        {
            return;
        }
        Update(batch, response.Value.Response, response.Value.IsQuery);
        await sunatBatchRepository.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="batch">Valor de entrada 'batch'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task ProcessVoidingAsync(VoidingCommunication batch, CancellationToken cancellationToken)
    {
        var response = await RunAsync(batch.Company, batch.Status, batch.Ticket, access => generator.GenerateSigned(batch, batch.Company, access.Certificate), cancellationToken);
        if (response is null)
        {
            return;
        }
        Update(batch, response.Value.Response, response.Value.IsQuery);
        await sunatBatchRepository.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="company">Valor de entrada 'company'.</param>
    /// <param name="status">Valor de entrada 'status'.</param>
    /// <param name="ticket">Valor de entrada 'ticket'.</param>
    /// <param name="create">Valor de entrada 'create'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task<(SunatBatchResponse Response, bool IsQuery)?> RunAsync(Company company, BatchSubmissionStatus status, string ticket, Func<SunatCredentials, SignedDocument> create, CancellationToken cancellationToken)
    {
        using var access = await credentials.GetAsync(company, cancellationToken);
        if (access is null)
        {
            logger.LogWarning(AppResponseMessages.TechnicalLogs.Message016, company.Id);
            return (new SunatBatchResponse(SubmissionResult.NotReceived, ticket, null, AppResponseMessages.Availability.SunatCredentialsRequired, null, 0), false);
        }

        return status == BatchSubmissionStatus.Sent && !string.IsNullOrWhiteSpace(ticket)
            ? (await sunat.QueryTicketAsync(company, ticket, access, cancellationToken), true)
            : (await sunat.SendBatchAsync(company, create(access), access, cancellationToken), false);
    }

    /// <summary>
    /// Actualiza la información solicitada.
    /// </summary>
    /// <param name="batch">Valor de entrada 'batch'.</param>
    /// <param name="response">Valor de entrada 'response'.</param>
    /// <param name="query">Valor de entrada 'query'.</param>
    private void Update(DailySummary batch, SunatBatchResponse response, bool query)
    {
        UpdateCommon(batch, response, query, batch.Details.Select(x => x.Document),
            data =>
            {
                batch.Status = data.Status;
                batch.Ticket = data.Ticket;
                batch.SunatCode = data.Code;
                batch.SunatMessage = data.Message;
                batch.SubmissionDate = data.SubmissionDate;
                batch.ResponseDate = data.ResponseDate;
                batch.AttemptQuery = data.Attempts;
                batch.NextAttemptAt = data.Next;
            });
    }

    /// <summary>
    /// Actualiza la información solicitada.
    /// </summary>
    /// <param name="batch">Valor de entrada 'batch'.</param>
    /// <param name="response">Valor de entrada 'response'.</param>
    /// <param name="query">Valor de entrada 'query'.</param>
    private void Update(VoidingCommunication batch, SunatBatchResponse response, bool query)
    {
        UpdateCommon(batch, response, query, batch.Details.Select(x => x.Document),
            data =>
            {
                batch.Status = data.Status;
                batch.Ticket = data.Ticket;
                batch.SunatCode = data.Code;
                batch.SunatMessage = data.Message;
                batch.SubmissionDate = data.SubmissionDate;
                batch.ResponseDate = data.ResponseDate;
                batch.AttemptQuery = data.Attempts;
                batch.NextAttemptAt = data.Next;
            });
    }

    /// <summary>
    /// Actualiza la información solicitada.
    /// </summary>
    /// <param name="batch">Valor de entrada 'batch'.</param>
    /// <param name="response">Valor de entrada 'response'.</param>
    /// <param name="query">Valor de entrada 'query'.</param>
    /// <param name="documents">Valor de entrada 'documents'.</param>
    /// <param name="apply">Valor de entrada 'apply'.</param>
    private void UpdateCommon(object batch, SunatBatchResponse response, bool query, IEnumerable<Document> documents,
        Action<(BatchSubmissionStatus Status, string Ticket, string Code, string Message, DateTime? SubmissionDate, DateTime? ResponseDate, int Attempts, DateTime? Next)> apply)
    {
        var (previousAttempts, previousTicket, previousSubmissionDate, previousResponseDate) = batch switch
        {
            DailySummary r => (r.AttemptQuery, r.Ticket, r.SubmissionDate, r.ResponseDate),
            VoidingCommunication b => (b.AttemptQuery, b.Ticket, b.SubmissionDate, b.ResponseDate),
            _ => throw new ArgumentOutOfRangeException(nameof(batch))
        };
        var attempts = previousAttempts + 1;
        var now = clock.GetUtcNow().UtcDateTime;
        var message = response.Message.Length > 1000 ? response.Message[..1000] : response.Message;
        var ticket = previousTicket ?? response.Ticket;
        if (!query && !string.IsNullOrWhiteSpace(response.Ticket) && response.Result == SubmissionResult.Accepted)
        {
            apply((BatchSubmissionStatus.Sent, ticket, response.Code, message, now, previousResponseDate, attempts, now.AddMinutes(1)));
            return;
        }
        var status = response.Result switch
        {
            SubmissionResult.Accepted or SubmissionResult.AcceptedWithObservations => BatchSubmissionStatus.Accepted,
            SubmissionResult.Rejected or SubmissionResult.NotReceived => BatchSubmissionStatus.Rejected,
            _ => BatchSubmissionStatus.SubmissionError
        };
        DateTime? next = status == BatchSubmissionStatus.SubmissionError ? now.AddMinutes(Math.Min(30, Math.Max(1, attempts))) : null;
        if (status == BatchSubmissionStatus.Accepted)
        {
            // El texto genérico de SUNAT habla de "entregar el comprobante": en un lote lo aceptado es la anulación.
            message = AppResponseMessages.ProviderMessages.CancellationAccepted;
        }

        apply((status, ticket, response.Code, message, previousSubmissionDate, now, attempts, next));
        if (status == BatchSubmissionStatus.Accepted)
        {
            foreach (var document in documents)
            {
                document.Status = DocumentStatus.Voided;
            }
        }
    }
}