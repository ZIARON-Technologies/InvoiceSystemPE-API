using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using System.Globalization;
using System.Text.RegularExpressions;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>
/// Comprobantes. El filtro por empresa de <see cref="AppDbContext"/> se aplica solo: la API ve la empresa activa y el
/// Worker (sin filtro) todas.
/// </summary>
public sealed partial class DocumentRepository(AppDbContext db) : IDocumentRepository
{

    /// <summary>
    /// Define el valor constante WithoutAccents.
    /// </summary>
    private const string WithoutAccents = "Latin1_General_CI_AI";

    /// <summary>
    /// Catálogo 01: factura.
    /// </summary>
    private const string InvoiceDocumentType = InvoiceSystemPE.Common.Catalogs.DocumentType.Invoice;

    /// <summary>
    /// Un envío que quedó en "Enviado" más de este tiempo se considera interrumpido (el proceso se cayó).
    /// </summary>
    private static readonly TimeSpan InterruptedSubmission = TimeSpan.FromMinutes(10);

    /// <summary>
    /// Lista paginada, del más reciente al más antiguo.
    /// </summary>
    /// <param name="filter">Valor de entrada 'filter'.</param>
    /// <param name="page">Valor de entrada 'page'.</param>
    /// <param name="size">Valor de entrada 'size'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
#pragma warning disable S3776
    public async Task<(List<Document> Items, int Total)> SearchAsync(DocumentFilter filter, int page, int size, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        ArgumentNullException.ThrowIfNull(filter);
        var query = db.Documents.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filter.DocumentType))
        {
            query = query.Where(c => c.DocumentType == filter.DocumentType);
        }

        if (filter.Status is { } status)
        {
            query = query.Where(c => c.Status == status);
        }

        if (filter.From is { } from)
        {
            var start = from.ToDateTime(TimeOnly.MinValue);
            query = query.Where(c => c.IssueDate >= start);
        }

        if (filter.Until is { } until)
        {
            var end = until.AddDays(1).ToDateTime(TimeOnly.MinValue);
            query = query.Where(c => c.IssueDate < end);
        }

        if (!string.IsNullOrWhiteSpace(filter.Text))
        {
            var text = filter.Text.Trim().ToUpperInvariant();
            var seriesNumber = SeriesNumber().Match(text);
            if (seriesNumber.Success)
            {
                // "F001-25": ese comprobante y sus relacionados (las notas que lo modifican y, si es una nota,
                // el comprobante que modifica). Cada lista filtra después por su tipo.
                var series = seriesNumber.Groups[1].Value;
                var number = int.Parse(seriesNumber.Groups[2].Value, CultureInfo.InvariantCulture);
                query = query.Where(c => (c.Series == series && c.Number == number)
                    || (c.ModifiedDocumentSeries == series && c.ModifiedDocumentNumber == number)
                    || db.Documents.Any(n => n.ModifiedDocumentId == c.Id && n.Series == series && n.Number == number));
            }
            else
            {
                var pattern = $"%{text.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]")}%";
                query = db.Database.IsRelational()
                    ? query.Where(c => EF.Functions.Like(c.CustomerDocumentNumber, pattern)
                        || EF.Functions.Like(EF.Functions.Collate(c.CustomerName, WithoutAccents), pattern))
                    : query.Where(c => c.CustomerDocumentNumber.Contains(text) || c.CustomerName.Contains(text, StringComparison.CurrentCultureIgnoreCase));
            }
        }

        if (filter.State is { } state)
        {
            query = FilterStatus(query, state);
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(c => c.IssueDate).ThenByDescending(c => c.Id)
            .Skip((page - 1) * size).Take(size)
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    /// <summary>
    /// Detalle con ítems, cuotas y estado en SUNAT.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<Document> GetAsync(Guid publicId, CancellationToken cancellationToken = default)
    {
        return db.Documents
            .Include(c => c.Items)
            .Include(c => c.Installments)
            .Include(c => c.Prepayments)
            .AsSplitQuery()
            .FirstOrDefaultAsync(c => c.PublicId == publicId, cancellationToken);
    }

    /// <summary>
    /// Notas emitidas para un comprobante, de la más reciente a la más antigua.
    /// </summary>
    /// <param name="modifiedDocumentId">Valor de entrada 'modifiedDocumentId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<List<Document>> ListNotesAsync(long modifiedDocumentId, CancellationToken cancellationToken = default)
    {
        return db.Documents.AsNoTracking()
            .Where(c => c.ModifiedDocumentId == modifiedDocumentId)
            .OrderByDescending(c => c.IssueDate).ThenByDescending(c => c.Id)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Última solicitud de anulación y notas vigentes de cada comprobante (para el listado y el detalle).
    /// </summary>
    /// <param name="ids">Comprobantes.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>La situación de los comprobantes que tienen anulación o notas (los demás no aparecen).</returns>
    public async Task<Dictionary<long, DocumentStateData>> GetStatusAsync(IReadOnlyCollection<long> ids, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(ids);
        var result = new Dictionary<long, DocumentStateData>();
        if (ids.Count == 0)
        {
            return result;
        }

        // Un comprobante se anula por baja (facturas y sus notas) o por resumen (boletas y sus notas): el lote más reciente manda.
        var voidings = await db.VoidingCommunicationDetails.AsNoTracking()
            .Where(d => ids.Contains(d.DocumentId))
            .Select(d => new VoidingBatch(d.DocumentId, d.VoidingCommunicationId, d.VoidingCommunication.Status, d.VoidingCommunication.Identifier, d.VoidingCommunication.SunatMessage))
            .ToListAsync(cancellationToken);
        var summaries = await db.DailySummariesDetails.AsNoTracking()
            .Where(d => ids.Contains(d.DocumentId) && d.Condition == ConditionSummary.Void)
            .Select(d => new VoidingBatch(d.DocumentId, d.DailySummaryId, d.DailySummary.Status, d.DailySummary.Identifier, d.DailySummary.SunatMessage))
            .ToListAsync(cancellationToken);
        var lastItems = voidings.Concat(summaries)
            .GroupBy(l => l.DocumentId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(l => l.BatchId).First());

        // Notas vigentes (no rechazadas ni anuladas): pocas por comprobante, se traen una a una.
        var notes = await db.Documents.AsNoTracking()
            .Where(c => c.ModifiedDocumentId != null && ids.Contains(c.ModifiedDocumentId.Value)
                && c.Status != DocumentStatus.Rejected && c.Status != DocumentStatus.Voided)
            .OrderBy(c => c.Id)
            .Select(c => new { Id = c.ModifiedDocumentId.Value, c.DocumentType, c.Total, c.ReasonCode, c.Series, c.Number })
            .ToListAsync(cancellationToken);

        foreach (var id in lastItems.Keys.Concat(notes.Select(n => n.Id)).Distinct())
        {
            lastItems.TryGetValue(id, out var batch);
            var credits = notes.Where(n => n.Id == id && n.DocumentType == DocumentType.CreditNote).ToList();
            var total = credits.Find(n => CreditNoteReason.VoidsFully(n.ReasonCode));
            result[id] = new DocumentStateData(
                id,
                batch?.Status,
                batch?.Identifier,
                batch?.Message,
                credits.Count,
                notes.Count(n => n.Id == id && n.DocumentType == DocumentType.DebitNote))
            {
                CreditNotesTotal = credits.Sum(n => n.Total),
                VoidedWithNote = total is null ? null : string.Create(CultureInfo.InvariantCulture, $"{total.Series}-{total.Number:00000000}")
            };
        }

        return result;
    }

    /// <summary>Filtra por notas vigentes o por el estado de la anulación.</summary>
    /// <param name="query">Consulta de comprobantes.</param>
    /// <param name="state">Situación pedida.</param>
    /// <returns>La consulta filtrada.</returns>
    private IQueryable<Document> FilterStatus(IQueryable<Document> query, DocumentStateFilter state)
    {
        var notes = db.Documents.Where(n => n.Status != DocumentStatus.Rejected && n.Status != DocumentStatus.Voided);
        var voidings = db.VoidingCommunicationDetails;
        var summaries = db.DailySummariesDetails.Where(d => d.Condition == ConditionSummary.Void);
        var inProcess = query.Where(c =>
            voidings.Any(d => d.DocumentId == c.Id && d.VoidingCommunication.Status != BatchSubmissionStatus.Rejected && d.VoidingCommunication.Status != BatchSubmissionStatus.Accepted)
            || summaries.Any(d => d.DocumentId == c.Id && d.DailySummary.Status != BatchSubmissionStatus.Rejected && d.DailySummary.Status != BatchSubmissionStatus.Accepted));

        return state switch
        {
            DocumentStateFilter.WithCreditNote => query.Where(c => notes.Any(n => n.ModifiedDocumentId == c.Id && n.DocumentType == DocumentType.CreditNote)),
            DocumentStateFilter.WithDebitNote => query.Where(c => notes.Any(n => n.ModifiedDocumentId == c.Id && n.DocumentType == DocumentType.DebitNote)),
            DocumentStateFilter.VoidingInProcess => inProcess.Where(c => c.Status != DocumentStatus.Voided),
            // Rechazada: tiene un lote rechazado, ninguno en curso y no quedó anulado.
            _ => query.Where(c => c.Status != DocumentStatus.Voided
                && (voidings.Any(d => d.DocumentId == c.Id && d.VoidingCommunication.Status == BatchSubmissionStatus.Rejected)
                    || summaries.Any(d => d.DocumentId == c.Id && d.DailySummary.Status == BatchSubmissionStatus.Rejected))
                && !voidings.Any(d => d.DocumentId == c.Id && d.VoidingCommunication.Status != BatchSubmissionStatus.Rejected && d.VoidingCommunication.Status != BatchSubmissionStatus.Accepted)
                && !summaries.Any(d => d.DocumentId == c.Id && d.DailySummary.Status != BatchSubmissionStatus.Rejected && d.DailySummary.Status != BatchSubmissionStatus.Accepted))
        };
    }

    /// <summary>Un lote (baja o resumen) que anula un comprobante.</summary>
    /// <param name="DocumentId">Comprobante.</param>
    /// <param name="BatchId">Identificador interno del lote (mayor = más reciente).</param>
    /// <param name="Status">Estado del lote.</param>
    /// <param name="Identifier">RA-… o RC-….</param>
    /// <param name="Message">Mensaje de SUNAT.</param>
    private sealed record VoidingBatch(long DocumentId, long BatchId, BatchSubmissionStatus Status, string Identifier, string Message);

    /// <summary>El comprobante creado antes con la misma clave de idempotencia, o <c>null</c>.</summary>
    /// <param name="idempotencyKey">Clave de idempotencia (opcional).</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<Document> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default)
    {
        return db.Documents
            .Include(c => c.Items)
            .Include(c => c.Installments)
            .Include(c => c.Prepayments)
            .AsSplitQuery()
            .FirstOrDefaultAsync(c => c.IdempotencyKey == idempotencyKey, cancellationToken);
    }

    /// <summary>
    /// Comprobantes (su <c>PublicId</c>) que el Worker debe enviar: pendientes, con error temporal cuyo próximo intento
    /// ya llegó, o cuyo envío quedó interrumpido. Del más antiguo al más reciente.
    /// </summary>
    /// <param name="nowUtc">Valor de entrada 'nowUtc'.</param>
    /// <param name="max">Valor de entrada 'max'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    /// <remarks>
    /// Incluye los que quedaron en "Enviado" por más de 10 minutos: el proceso que los enviaba se interrumpió y no
    /// se sabe si SUNAT los recibió. Al reenviarlos, si SUNAT ya los tenía, responde 1033.
    /// </remarks>
    public Task<List<Guid>> ListBySendAsync(DateTime nowUtc, int max, CancellationToken cancellationToken = default)
    {
        var interrupted = nowUtc - InterruptedSubmission;

        return db.Documents
            .Where(c => (c.Status == DocumentStatus.SubmissionPending && (c.NextAttemptAt == null || c.NextAttemptAt <= nowUtc))
                || (c.Status == DocumentStatus.SubmissionError && c.NextAttemptAt != null && c.NextAttemptAt <= nowUtc)
                || (c.Status == DocumentStatus.Sent && c.SubmissionDate != null && c.SubmissionDate < interrupted))
            .OrderBy(c => c.Id)
            .Select(c => c.PublicId)
            .Take(max)
            .ToListAsync(cancellationToken);
    }

    /// <summary>El comprobante con sus ítems, cuotas, empresa y credencial (con seguimiento de cambios), o <c>null</c>.</summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<Document> GetForSendAsync(Guid publicId, CancellationToken cancellationToken = default)
    {
        return db.Documents
            .Include(c => c.Company).ThenInclude(e => e.Credential)
            .Include(c => c.Items)
            .Include(c => c.Installments)
            .Include(c => c.Prepayments)
            .AsSplitQuery()
            .FirstOrDefaultAsync(c => c.PublicId == publicId, cancellationToken);
    }

    /// <summary>
    /// Facturas de anticipo aceptadas de un cliente, en una moneda, que todavía no se descontaron en otra factura
    /// (o cuya factura final fue rechazada o anulada).
    /// </summary>
    /// <param name="customerDocumentNumber">Documento del cliente.</param>
    /// <param name="currency">Moneda.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Anticipos disponibles, del más antiguo al más reciente.</returns>
    public Task<List<Document>> ListAvailablePrepaymentsAsync(string customerDocumentNumber, string currency, CancellationToken cancellationToken = default)
    {
        return db.Documents.AsNoTracking()
            .Where(c => c.DocumentType == InvoiceDocumentType && c.IsPrepayment
                && (c.Status == DocumentStatus.Accepted || c.Status == DocumentStatus.AcceptedWithObservations)
                && c.CustomerDocumentNumber == customerDocumentNumber && c.Currency == currency
                && !db.PrepaymentDocuments.Any(a => a.PrepaymentId == c.Id
                    && a.Document.Status != DocumentStatus.Rejected && a.Document.Status != DocumentStatus.Voided))
            .OrderBy(c => c.IssueDate).ThenBy(c => c.Id)
            .Take(50)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Última factura o boleta emitida al cliente (sin anticipos, borradores, rechazados ni anulados), con sus ítems.
    /// </summary>
    /// <param name="customerDocumentNumber">Documento del cliente.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El comprobante, o nulo si no hay ventas previas al cliente.</returns>
    public Task<Document> CustomerLastSaleAsync(string customerDocumentNumber, CancellationToken cancellationToken = default)
    {
        return IssuedSales(db.Documents.AsNoTracking().Include(c => c.Items))
            .Where(c => c.CustomerDocumentNumber == customerDocumentNumber)
            .OrderByDescending(c => c.IssueDate).ThenByDescending(c => c.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>Ítems más vendidos desde una fecha en la moneda indicada, con el precio de su última venta.</summary>
    /// <param name="currency">Moneda de las ventas.</param>
    /// <param name="from">Fecha de emisión mínima (hora de Perú).</param>
    /// <param name="max">Cantidad máxima de ítems.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Ítems del más vendido al menos vendido.</returns>
    public async Task<List<FrequentItem>> FrequentItemsAsync(string currency, DateTime from, int max, CancellationToken cancellationToken = default)
    {
        var sales = IssuedSales(db.Documents.AsNoTracking()).Where(c => c.Currency == currency && c.IssueDate >= from);
        var groups = await db.Set<DocumentLine>().AsNoTracking()
            .Where(i => sales.Any(c => c.Id == i.DocumentId))
            .GroupBy(i => i.Description)
            .Select(g => new { Description = g.Key, Times = g.Count(), LastId = g.Max(i => i.Id) })
            .OrderByDescending(g => g.Times).ThenByDescending(g => g.LastId)
            .Take(max)
            .ToListAsync(cancellationToken);
        var ids = groups.Select(g => g.LastId).ToList();
        var lastItems = await db.Set<DocumentLine>().AsNoTracking()
            .Where(i => ids.Contains(i.Id))
            .Select(i => new { i.Id, i.UnitPrice, i.IgvAffectationType })
            .ToDictionaryAsync(i => i.Id, cancellationToken);
        return [.. groups.Select(g => new FrequentItem(g.Description, lastItems[g.LastId].UnitPrice, lastItems[g.LastId].IgvAffectationType, g.Times))];
    }

    /// <summary>Facturas y boletas de venta ya emitidas: sin anticipos, borradores, rechazos ni anulaciones.</summary>
    private static IQueryable<Document> IssuedSales(IQueryable<Document> query)
    {
        return query.Where(c => (c.DocumentType == InvoiceDocumentType || c.DocumentType == InvoiceSystemPE.Common.Catalogs.DocumentType.Receipt) && !c.IsPrepayment
            && c.Status != DocumentStatus.Draft && c.Status != DocumentStatus.Rejected && c.Status != DocumentStatus.Voided);
    }

    /// <summary>
    /// Indica si la factura de anticipo ya se descontó en una factura vigente.
    /// </summary>
    /// <param name="prepaymentId">Id interno de la factura de anticipo.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Verdadero si ya se usó.</returns>
    public Task<bool> AppliedPrepaymentAsync(long prepaymentId, CancellationToken cancellationToken = default)
    {
        return db.PrepaymentDocuments.AnyAsync(a => a.PrepaymentId == prepaymentId
            && a.Document.Status != DocumentStatus.Rejected && a.Document.Status != DocumentStatus.Voided, cancellationToken);
    }

    /// <summary>
    /// Comprobantes emitidos en el rango de fechas, con sus archivos, hasta el máximo indicado.
    /// </summary>
    /// <param name="from">Fecha inicial (inclusive).</param>
    /// <param name="until">Fecha final (inclusive).</param>
    /// <param name="max">Cantidad máxima de comprobantes.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Los comprobantes.</returns>
    public Task<List<Document>> ListFilesAsync(DateOnly from, DateOnly until, int max, CancellationToken cancellationToken = default)
    {
        var start = from.ToDateTime(TimeOnly.MinValue);
        var end = until.AddDays(1).ToDateTime(TimeOnly.MinValue);
        return db.Documents.AsNoTracking().Where(x => x.IssueDate >= start && x.IssueDate < end)
            .OrderBy(x => x.IssueDate).ThenBy(x => x.Id).Take(max).ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Inicia una transacción en la base de datos. Cada cambio que se guarde hasta <see cref="ITransaction.ConfirmAsync"/>
    /// se confirma junto; si no se confirma, se deshace al liberar la transacción.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ITransaction> StartTransactionAsync(CancellationToken cancellationToken = default)
    {
        return db.Database.IsRelational()
            ? new Transaction(await db.Database.BeginTransactionAsync(cancellationToken))
            : new Transaction(null);
    }

    /// <summary>Bloquea la cuenta durante la comprobación de cuota y el registro del comprobante.</summary>
    public async Task BlockAccountAsync(int accountId, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message028);
        }

        if (db.Database.IsSqlServer())
        {
            if (db.Database.CurrentTransaction is null)
            {
                throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message029);
            }

            var exists = await db.Accounts.FromSql($"SELECT * FROM [Platform].[Account] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {accountId}").AsNoTracking().AnyAsync(cancellationToken);
            if (!exists)
            {
                throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message030);
            }
        }
    }

    /// <summary>
    /// Bloquea la cuenta dueña de la empresa durante la transacción (el mismo bloqueo que la emisión): así un pedido de
    /// baja repetido, o una nota emitida al mismo tiempo, esperan a que termine el otro y ven su resultado.
    /// </summary>
    /// <param name="companyId">Empresa del comprobante.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Tarea que termina cuando se obtiene el bloqueo.</returns>
    public async Task BlockCompanyAccountAsync(int companyId, CancellationToken cancellationToken = default)
    {
        if (!db.Database.IsSqlServer())
        {
            return;
        }

        var accountId = await db.Companies.IgnoreQueryFilters().Where(e => e.Id == companyId).Select(e => e.AccountId).FirstOrDefaultAsync(cancellationToken);
        await BlockAccountAsync(accountId, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="document">Valor de entrada 'document'.</param>
    public void Add(Document document)
    {
        db.Documents.Add(document);
    }

    /// <summary>
    /// Agrega una línea a la bitácora de envíos a SUNAT.
    /// </summary>
    /// <param name="submission">Valor de entrada 'submission'.</param>
    public void RegisterSubmission(SunatSubmission submission)
    {
        db.SunatSubmissions.Add(submission);
    }

    /// <summary>
    /// Guarda los cambios. Devuelve <c>false</c> si otro proceso modificó el comprobante al mismo tiempo (por ejemplo,
    /// la API y el Worker intentando enviarlo a la vez); en ese caso no se guardó nada.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<bool> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [GeneratedRegex(@"^([A-Z0-9]{4})-0*(\d{1,8})$")]
    private static partial Regex SeriesNumber();

    /// <summary>
    /// Envuelve la transacción de EF Core (o ninguna, en memoria).
    /// </summary>
    private sealed class Transaction(IDbContextTransaction transaction) : ITransaction
    {

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        public Task ConfirmAsync(CancellationToken cancellationToken = default)
        {
            return transaction?.CommitAsync(cancellationToken) ?? Task.CompletedTask;
        }

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        /// <returns>El resultado de la operación.</returns>
        public ValueTask DisposeAsync()
        {
            return transaction?.DisposeAsync() ?? ValueTask.CompletedTask;
        }
    }
}