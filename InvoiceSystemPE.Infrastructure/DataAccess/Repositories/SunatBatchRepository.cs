using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Sunat;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;

using System.Globalization;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>
/// Lotes RA/RC, aislados por el filtro de empresa del contexto.
/// </summary>
public sealed class SunatBatchRepository(AppDbContext db) : ISunatBatchRepository
{

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<Document> GetDocumentAsync(Guid publicId, CancellationToken cancellationToken = default)
    {
        return db.Documents.Include(x => x.Items).FirstOrDefaultAsync(x => x.PublicId == publicId, cancellationToken);
    }

    /// <summary>
    /// Indica si el comprobante ya tiene una anulación (baja o resumen) sin respuesta final de SUNAT.
    /// </summary>
    /// <param name="documentId">Comprobante.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns><c>true</c> si hay una anulación en proceso.</returns>
    public async Task<bool> VoidingInProcessAsync(long documentId, CancellationToken cancellationToken = default)
    {
        // Rechazado y Aceptado son respuestas finales; Generado, Enviado y SubmissionError siguen en curso.
        return await db.VoidingCommunicationDetails.AnyAsync(d => d.DocumentId == documentId
                && d.VoidingCommunication.Status != BatchSubmissionStatus.Rejected && d.VoidingCommunication.Status != BatchSubmissionStatus.Accepted, cancellationToken)
            || await db.DailySummariesDetails.AnyAsync(d => d.DocumentId == documentId && d.Condition == ConditionSummary.Void
                && d.DailySummary.Status != BatchSubmissionStatus.Rejected && d.DailySummary.Status != BatchSubmissionStatus.Accepted, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="date">Valor de entrada 'date'.</param>
    /// <param name="voiding">Valor de entrada 'voiding'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<int> NumberNextAsync(int companyId, DateOnly date, bool voiding, CancellationToken cancellationToken = default)
    {
        var greater = voiding
            ? await db.VoidingCommunications.Where(x => x.CompanyId == companyId && x.GenerationDate == date).MaxAsync(x => (int?)x.SequenceNumber, cancellationToken)
            : await db.DailySummaries.Where(x => x.CompanyId == companyId && x.GenerationDate == date).MaxAsync(x => (int?)x.SequenceNumber, cancellationToken);

        return (greater ?? 0) + 1;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="summary">Valor de entrada 'summary'.</param>
    public void Add(DailySummary summary)
    {
        db.DailySummaries.Add(summary);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="voiding">Valor de entrada 'voiding'.</param>
    public void Add(VoidingCommunication voiding)
    {
        db.VoidingCommunications.Add(voiding);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<IReadOnlyList<SunatBatchSummary>> ListAsync(CancellationToken cancellationToken = default)
    {
        var summaries = await db.DailySummaries.AsNoTracking().OrderByDescending(x => x.GenerationDate)
            .Select(x => new
            {
                Batch = new SunatBatchSummary(x.Identifier, "RC", x.ReferenceDate, x.GenerationDate, x.Status, x.Ticket, x.SunatCode, x.SunatMessage),
                x.CreatedAt,
                x.ResponseDate,
                Documents = x.Details.OrderBy(d => d.Id).Select(d => new { d.Document.DocumentType, d.Document.Series, d.Document.Number }).ToList()
            })
            .ToListAsync(cancellationToken);
        var voidings = await db.VoidingCommunications.AsNoTracking().OrderByDescending(x => x.GenerationDate)
            .Select(x => new
            {
                Batch = new SunatBatchSummary(x.Identifier, "RA", x.ReferenceDate, x.GenerationDate, x.Status, x.Ticket, x.SunatCode, x.SunatMessage),
                x.CreatedAt,
                x.ResponseDate,
                Documents = x.Details.OrderBy(d => d.Id).Select(d => new { d.Document.DocumentType, d.Document.Series, d.Document.Number }).ToList()
            })
            .ToListAsync(cancellationToken);

        return [.. summaries.Concat(voidings)
            .Select(x => x.Batch with
            {
                // Se guardan en UTC; el panel muestra la hora de Perú, como la fecha de emisión.
                RequestDate = x.CreatedAt + PeruTime.DifferenceUtc,
                ResponseDate = x.ResponseDate + PeruTime.DifferenceUtc,
                Documents = [.. x.Documents.Select(c => new BatchDocument(c.DocumentType, $"{c.Series}-{c.Number.ToString("D8", CultureInfo.InvariantCulture)}"))]
            })
            .OrderByDescending(x => x.RequestDate)];
    }

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="identifier">Valor de entrada 'identifier'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<SunatBatchDetail> GetAsync(string identifier, CancellationToken cancellationToken = default)
    {
        var summary = await db.DailySummaries.Include(x => x.Details).ThenInclude(x => x.Document).FirstOrDefaultAsync(x => x.Identifier == identifier, cancellationToken);
        if (summary is not null)
        {
            return new(summary.Identifier, "RC", summary.ReferenceDate, summary.GenerationDate, summary.Status, summary.Ticket, summary.SunatCode, summary.SunatMessage, [.. summary.Details.Select(x => x.Document.Series + "-" + x.Document.Number)]);
        }
        var voiding = await db.VoidingCommunications.Include(x => x.Details).ThenInclude(x => x.Document).FirstOrDefaultAsync(x => x.Identifier == identifier, cancellationToken);

        return voiding is null ? null : new(voiding.Identifier, "RA", voiding.ReferenceDate, voiding.GenerationDate, voiding.Status, voiding.Ticket, voiding.SunatCode, voiding.SunatMessage, voiding.Details.Select(x => x.Document.Series + "-" + x.Document.Number).ToList());
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="now">Valor de entrada 'now'.</param>
    /// <param name="max">Valor de entrada 'max'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<IReadOnlyList<DailySummary>> ListPendingSummariesAsync(DateTime now, int max, CancellationToken cancellationToken = default)
    {
        return await db.DailySummaries.IgnoreQueryFilters().Include(x => x.Company).ThenInclude(x => x.Credential).Include(x => x.Details).ThenInclude(x => x.Document)
            .Where(x => x.Status == BatchSubmissionStatus.Generated || (x.Status == BatchSubmissionStatus.Sent && x.Ticket != null) || (x.Status == BatchSubmissionStatus.SubmissionError && (x.NextAttemptAt == null || x.NextAttemptAt <= now)))
            .OrderBy(x => x.GenerationDate).Take(max).ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="now">Valor de entrada 'now'.</param>
    /// <param name="max">Valor de entrada 'max'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<IReadOnlyList<VoidingCommunication>> ListPendingVoidingsAsync(DateTime now, int max, CancellationToken cancellationToken = default)
    {
        return await db.VoidingCommunications.IgnoreQueryFilters().Include(x => x.Company).ThenInclude(x => x.Credential).Include(x => x.Details).ThenInclude(x => x.Document)
            .Where(x => x.Status == BatchSubmissionStatus.Generated || (x.Status == BatchSubmissionStatus.Sent && x.Ticket != null) || (x.Status == BatchSubmissionStatus.SubmissionError && (x.NextAttemptAt == null || x.NextAttemptAt <= now)))
            .OrderBy(x => x.GenerationDate).Take(max).ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<bool> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await db.SaveChangesAsync(cancellationToken) > 0;
    }
}