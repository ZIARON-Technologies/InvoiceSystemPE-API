using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>
/// Lecturas agregadas para el panel. Aunque se desactiva el filtro global para la vista multiempresa,
/// la consulta siempre se restringe a una relación activa <c>CompanyUser</c> del usuario autenticado.
/// </summary>
public sealed class PanelRepository(AppDbContext db) : IPanelRepository
{
    /// <summary>
    /// Obtiene los comprobantes de una empresa dentro de un período cerrado por fechas.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="from">Inicio inclusivo en hora de Perú.</param>
    /// <param name="untilExclusive">Fin exclusivo en hora de Perú.</param>
    /// <param name="cancellationToken">Token para cancelar la consulta.</param>
    /// <returns>Filas mínimas para los cálculos y la exportación.</returns>
    public async Task<IReadOnlyList<DocumentReportRow>> ListDocumentsAsync(int companyId, DateTime from, DateTime untilExclusive, CancellationToken cancellationToken = default)
    {
        return await db.Documents.AsNoTracking()
            .Where(c => c.CompanyId == companyId && c.IssueDate >= from && c.IssueDate < untilExclusive)
            .OrderByDescending(c => c.IssueDate).ThenByDescending(c => c.Id)
            .Select(c => new DocumentReportRow(c.PublicId, c.DocumentType, c.Series, c.Number,
                c.IssueDate, c.CustomerName, c.CustomerDocumentNumber, c.Currency, c.Total, c.Status, c.SunatMessage)
            {
                Id = c.Id,
                ModifiedDocument = c.ModifiedDocumentSeries != null && c.ModifiedDocumentNumber != null
                    ? c.ModifiedDocumentSeries + "-" + c.ModifiedDocumentNumber.Value.ToString("D8")
                    : null
            })
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Comprobantes de venta (factura, boleta y notas) de la empresa en un período, con los importes que pide el
    /// Registro de Ventas e Ingresos Electrónico (SIRE).
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="from">Inicio inclusivo en hora de Perú.</param>
    /// <param name="untilExclusive">Fin exclusivo en hora de Perú.</param>
    /// <param name="cancellationToken">Token para cancelar la consulta.</param>
    /// <returns>Filas ordenadas por fecha, tipo, serie y número.</returns>
    public async Task<IReadOnlyList<SaleRecordRow>> ListSaleRecordAsync(int companyId, DateTime from, DateTime untilExclusive, CancellationToken cancellationToken = default)
    {
        string[] types = [DocumentType.Invoice, DocumentType.Receipt, DocumentType.CreditNote, DocumentType.DebitNote];
        return await db.Documents.AsNoTracking()
            .Where(c => c.CompanyId == companyId && c.IssueDate >= from && c.IssueDate < untilExclusive && types.Contains(c.DocumentType))
            .OrderBy(c => c.IssueDate.Date).ThenBy(c => c.DocumentType).ThenBy(c => c.Series).ThenBy(c => c.Number)
            .Select(c => new SaleRecordRow(c.DocumentType, c.Series, c.Number, c.IssueDate,
                c.CustomerDocumentType, c.CustomerDocumentNumber, c.CustomerName, c.ExportTotal,
                c.TaxableTotal - c.TaxablePrepayments, c.TotalIgv, c.ExemptTotal - c.ExemptPrepayments,
                c.NontaxableTotal - c.NontaxablePrepayments, c.TotalIcbper, c.Total, c.Currency, c.ExchangeRate, c.Status,
                c.ModifiedDocumentType, c.ModifiedDocumentSeries, c.ModifiedDocumentNumber,
                c.ModifiedDocument != null ? c.ModifiedDocument.IssueDate : null))
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Obtiene el resumen de todas las empresas activas a las que el usuario tiene acceso. La relación se hace
    /// dentro de la consulta para que nunca se pueda pedir la vista de otro usuario.
    /// </summary>
    /// <param name="userPublicId">Identificador público del usuario autenticado.</param>
    /// <param name="from">Inicio inclusivo del período.</param>
    /// <param name="untilExclusive">Fin exclusivo del período.</param>
    /// <param name="cancellationToken">Token para cancelar la consulta.</param>
    /// <returns>Empresas con sus totales y alertas básicas.</returns>
    public async Task<IReadOnlyList<MulticompanySummaryRow>> ListMulticompanySummaryAsync(Guid userPublicId, DateTime from, DateTime untilExclusive, CancellationToken cancellationToken = default)
    {
        var companies = await db.Companies.AsNoTracking()
            .Where(e => e.Active && e.Users.Any(a => a.Active && a.User.PublicId == userPublicId))
            .Select(e => new
            {
                e.Id,
                e.PublicId,
                e.Ruc,
                e.LegalName,
                e.Credential.CertificateExpiresAt
            })
            .ToListAsync(cancellationToken);

        var ids = companies.Select(e => e.Id).ToList();
        var documents = await db.Documents.IgnoreQueryFilters().AsNoTracking()
            .Where(c => ids.Contains(c.CompanyId) && c.IssueDate >= from && c.IssueDate < untilExclusive)
            .GroupBy(c => c.CompanyId)
            .Select(g => new
            {
                CompanyId = g.Key,
                // Ventas en soles aceptadas: la nota de crédito resta.
                SalesTotal = g.Where(c => (c.Status == Common.Enums.DocumentStatus.Accepted || c.Status == Common.Enums.DocumentStatus.AcceptedWithObservations) && c.Currency == Currency.Soles)
                    .Sum(c => (decimal?)(c.DocumentType == DocumentType.CreditNote ? -c.Total : c.Total)) ?? 0m,
                Issued = g.Count(),
                Pending = g.Count(c => c.Status == Common.Enums.DocumentStatus.SubmissionPending || c.Status == Common.Enums.DocumentStatus.Sent || c.Status == Common.Enums.DocumentStatus.SubmissionError),
                Rejected = g.Count(c => c.Status == Common.Enums.DocumentStatus.Rejected)
            })
            .ToDictionaryAsync(x => x.CompanyId, cancellationToken);

        return [.. companies.Select(e =>
        {
            var data = documents.GetValueOrDefault(e.Id);
            return new MulticompanySummaryRow(e.PublicId, e.Ruc, e.LegalName, data?.SalesTotal ?? 0m,
                data?.Issued ?? 0, data?.Pending ?? 0, data?.Rejected ?? 0, e.CertificateExpiresAt);
        }).OrderByDescending(e => e.SalesTotal).ThenBy(e => e.LegalName)];
    }

    /// <summary>Empresas activas cuyo certificado vence antes de <paramref name="until"/> (y no venció hace más de un día).</summary>
    /// <param name="from">Límite inferior (UTC).</param>
    /// <param name="until">Límite superior (UTC).</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Las empresas con sus administradores.</returns>
    public async Task<IReadOnlyList<ExpiringCertificate>> ExpiringCertificatesAsync(DateTime from, DateTime until, CancellationToken cancellationToken = default)
    {
        var rows = await db.Companies.AsNoTracking()
            .Where(e => e.Active && e.Credential != null && e.Credential.CertificateExpiresAt >= from && e.Credential.CertificateExpiresAt < until)
            .Select(e => new
            {
                e.Id,
                e.AccountId,
                e.LegalName,
                Expires = e.Credential.CertificateExpiresAt.Value,
                Admins = e.Users
                    .Where(a => a.Active && a.VoidedAt == null && a.User.Active && a.Role.IsAdmin)
                    .Select(a => new { a.User.Email, a.User.Names })
                    .ToList()
            })
            .ToListAsync(cancellationToken);

        return [.. rows.Select(f => new ExpiringCertificate(f.Id, f.AccountId, f.LegalName, f.Expires,
            f.Admins.Select(a => (a.Email, a.Names)).ToList()))];
    }
}