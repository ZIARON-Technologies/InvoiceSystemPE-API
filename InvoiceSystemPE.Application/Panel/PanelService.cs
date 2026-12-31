using InvoiceSystemPE.Application.Documents;
using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Sunat;
using System.Globalization;
using System.Text;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Panel;

/// <summary>Indicadores y reportes de ventas de la empresa activa.</summary>
public sealed class PanelService(IPanelRepository panelRepository, ICompanyRepository companyRepository, IDocumentRepository documentRepository, IAuditLog audit, TimeProvider clock) : IPanelService
{
    private const int WeekDays = 7;
    private const int MaxRecent = 8;
    private const int CertificateAlertDays = 30;

    /// <summary>Obtiene los indicadores operativos de la empresa activa.</summary>
    public async Task<ApiResponse<CompanyPanel>> GetCompanyAsync(int companyId, CancellationToken cancellationToken = default)
    {
        var now = PeruTime.Now(clock);
        var today = DateOnly.FromDateTime(now);
        var monthStart = new DateOnly(today.Year, today.Month, 1);
        var weekStart = today.AddDays(-(WeekDays - 1));
        // Se lee desde lo más antiguo que se necesite: el mes, la semana o ayer (el día 1, ayer es del mes anterior).
        var from = new[] { monthStart, weekStart, today.AddDays(-1) }.Min();
        var readItems = await panelRepository.ListDocumentsAsync(companyId, from.ToDateTime(TimeOnly.MinValue), today.AddDays(1).ToDateTime(TimeOnly.MinValue), cancellationToken);
        var documents = readItems.Where(c => DateOnly.FromDateTime(c.IssueDate) >= monthStart).ToList();
        var sales = readItems.Where(c => IsAccepted(c) && c.Currency == Currency.Soles).ToList();
        decimal OfSales(DateOnly date) => sales.Where(c => DateOnly.FromDateTime(c.IssueDate) == date).Sum(Net);
        var todayOf = documents.Where(c => DateOnly.FromDateTime(c.IssueDate) == today).ToList();

        var recentItems = documents.Take(MaxRecent).ToList();
        var states = documentRepository is null
            ? []
            : await documentRepository.GetStatusAsync([.. recentItems.Select(c => c.Id)], cancellationToken);
        var weekSales = Enumerable.Range(0, WeekDays).Select(d => weekStart.AddDays(d))
            .Select(date => new PanelDailySale(date, OfSales(date)))
            .ToList();
        var byType = documents.Where(IsAccepted)
            .GroupBy(c => c.DocumentType)
            .OrderBy(g => g.Key)
            .Select(g => new PanelTypeCount(g.Key, DocumentTexts.Type(g.Key), g.Count(), g.Where(c => c.Currency == Currency.Soles).Sum(c => c.Total)))
            .ToList();

        var result = new CompanyPanel(
            OfSales(today),
            sales.Where(c => DateOnly.FromDateTime(c.IssueDate) >= monthStart).Sum(Net),
            todayOf.Count,
            documents.Count(IsPending), documents.Count(c => c.Status == DocumentStatus.Rejected),
            weekSales,
            [.. recentItems.Select(c => MapDocument(c) with { State = DocumentTexts.State(c.Status, c.ModifiedDocument, states.GetValueOrDefault(c.Id)) })],
            CreateAlerts(documents, null, today))
        {
            YesterdaySales = OfSales(today.AddDays(-1)),
            DollarsMonthSales = documents.Where(c => IsAccepted(c) && c.Currency != Currency.Soles).Sum(Net),
            ByType = byType,
            Voided = documents.Count(c => c.Status == DocumentStatus.Voided)
        };

        return ApiResponse<CompanyPanel>.Ok(result, AppResponseMessages.EndpointOperations.PanelGetCompany, AppResponseCodes.Messages.EndpointOperations.PanelGetCompany);
    }

    /// <summary>Obtiene la vista central de todas las empresas permitidas para el usuario.</summary>
    public async Task<ApiResponse<IReadOnlyList<CompanyPanelSummary>>> GetMulticompanyAsync(Guid userPublicId, CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(PeruTime.Now(clock));
        var from = new DateOnly(today.Year, today.Month, 1).ToDateTime(TimeOnly.MinValue);
        var until = today.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var summaries = await panelRepository.ListMulticompanySummaryAsync(userPublicId, from, until, cancellationToken);
        var result = summaries.Select(e => new CompanyPanelSummary(e.CompanyPublicId, e.Ruc, e.LegalName,
            e.SalesTotal, e.Issued, e.Pending, e.Rejected, e.CertificateExpiresAt,
            CreateAlerts([], e.CertificateExpiresAt, today))).ToList();

        return ApiResponse<IReadOnlyList<CompanyPanelSummary>>.Ok(result, AppResponseMessages.EndpointOperations.PanelGetMulticompany, AppResponseCodes.Messages.EndpointOperations.PanelGetMulticompany);
    }

    /// <summary>Obtiene ventas de un período para visualizar o exportar.</summary>
    public async Task<ApiResponse<SaleReport>> GetSaleReportAsync(int companyId, DateOnly from, DateOnly until, SaleReportFilter filter = null, CancellationToken cancellationToken = default)
    {
        if (until < from)
        {
            return ApiResponse<SaleReport>.Invalid("until", AppResponseMessages.BusinessErrors.Validation063, AppResponseCodes.Messages.BusinessErrors.Validation063);
        }

        if (from.AddMonths(13) <= until)
        {
            return ApiResponse<SaleReport>.Invalid("from", AppResponseMessages.BusinessErrors.Validation064, AppResponseCodes.Messages.BusinessErrors.Validation064);
        }

        var readItems = await panelRepository.ListDocumentsAsync(companyId, from.ToDateTime(TimeOnly.MinValue), until.AddDays(1).ToDateTime(TimeOnly.MinValue), cancellationToken);
        var type = TextHelper.Clean(filter?.DocumentType);
        var documents = readItems
            .Where(c => type is null || c.DocumentType == type)
            .Where(c => filter?.Status is null || c.Status == filter.Status
                || (filter.Status == DocumentStatus.Accepted && c.Status == DocumentStatus.AcceptedWithObservations)
                || (filter.Status == DocumentStatus.SubmissionPending && IsPending(c)))
            .ToList();
        var rows = documents.Select(MapReportRow).ToList();
        var report = new SaleReport(from, until,
            documents.Where(c => IsAccepted(c) && c.Currency == Currency.Soles).Sum(Net), documents.Count,
            documents.Count(IsPending), documents.Count(c => c.Status == DocumentStatus.Rejected), rows)
        {
            DollarsTotal = documents.Where(c => IsAccepted(c) && c.Currency != Currency.Soles).Sum(Net),
            Voided = documents.Count(c => c.Status == DocumentStatus.Voided)
        };

        return ApiResponse<SaleReport>.Ok(report, AppResponseMessages.EndpointOperations.PanelGetSales, AppResponseCodes.Messages.EndpointOperations.PanelGetSales);
    }

    /// <summary>Genera un CSV UTF-8 que Excel puede abrir, sin introducir una dependencia de licencia comercial.</summary>
    public async Task<ApiResponse<ReportFile>> ExportSalesAsync(int companyId, DateOnly from, DateOnly until, SaleReportFilter filter = null, CancellationToken cancellationToken = default)
    {
        var report = await GetSaleReportAsync(companyId, from, until, filter, cancellationToken);
        if (!report.Status)
        {
            return ApiResponse<ReportFile>.Invalid(report.FieldErrors, report.MessageCode, report.MessageCodes);
        }

        // Excel en español: separador ";" y tipos y estados en palabras; "Importe neto" resta las notas de crédito.
        var content = new StringBuilder("\uFEFFFecha;Tipo;Comprobante;Modifica a;Cliente;Documento;Moneda;Total;Importe neto;Estado;Mensaje SUNAT\r\n");
        foreach (var row in report.Value.Documents)
        {
            content.AppendLine(string.Join(';', Escape(row.Date), Escape(row.NameType), Escape(row.SeriesNumber), Escape(row.ModifiedDocument),
                Escape(row.Customer), Escape(row.CustomerDocument), Escape(row.Currency), row.Total.ToString("0.00", CultureInfo.InvariantCulture),
                row.NetAmount.ToString("0.00", CultureInfo.InvariantCulture), Escape(row.NameStatus), Escape(row.SunatMessage)));
        }

        var name = $"ventas_{from:yyyy-MM-dd}_{until:yyyy-MM-dd}.csv";
        await RegisterExportAsync(companyId, "Excel de ventas", from, until, cancellationToken);
        return ApiResponse<ReportFile>.Ok(new ReportFile(name, "text/csv; charset=utf-8", Encoding.UTF8.GetBytes(content.ToString())));
    }

    /// <summary>
    /// Genera el archivo de reemplazo de la propuesta del Registro de Ventas e Ingresos Electrónico (SIRE) de un mes.
    /// </summary>
    public async Task<ApiResponse<ReportFile>> ExportSireAsync(int companyId, DateOnly from, DateOnly until, CancellationToken cancellationToken = default)
    {
        if (until < from || until.Year != from.Year || until.Month != from.Month)
        {
            return ApiResponse<ReportFile>.Invalid("from", AppResponseMessages.BusinessErrors.Validation065, AppResponseCodes.Messages.BusinessErrors.Validation065);
        }

        var company = await companyRepository.GetAsync(companyId, cancellationToken);
        if (company is null)
        {
            return ApiResponse<ReportFile>.NotFound(AppResponseMessages.BusinessErrors.NotFound009, AppResponseCodes.Messages.BusinessErrors.NotFound009);
        }

        var start = new DateOnly(from.Year, from.Month, 1);
        var rows = await panelRepository.ListSaleRecordAsync(companyId, start.ToDateTime(TimeOnly.MinValue), start.AddMonths(1).ToDateTime(TimeOnly.MinValue), cancellationToken);
        var content = SireSaleRecord.Generate(company.Ruc, company.LegalName, start, rows);
        var name = SireSaleRecord.FileName(company.Ruc, start, content.Length > 0);
        await RegisterExportAsync(companyId, "SIRE (RVIE)", start, start.AddMonths(1).AddDays(-1), cancellationToken);

        return ApiResponse<ReportFile>.Ok(new ReportFile(name, "text/plain; charset=utf-8", new UTF8Encoding(false).GetBytes(content)));
    }

    /// <summary>Deja en la actividad qué reporte se exportó y de qué período.</summary>
    /// <param name="companyId">Empresa.</param>
    /// <param name="report">Nombre del reporte.</param>
    /// <param name="from">Inicio del período.</param>
    /// <param name="until">Fin del período.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>La tarea de la operación.</returns>
    private Task RegisterExportAsync(int companyId, string report, DateOnly from, DateOnly until, CancellationToken cancellationToken)
    {
        return audit is null
            ? Task.CompletedTask
            : audit.RegisterOperationAsync(AuditActions.ExportedReport, companyId, null, null,
                new { Report = report, From = from.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), Until = until.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) }, cancellationToken);
    }

    private static bool IsAccepted(DocumentReportRow document) => document.Status is DocumentStatus.Accepted or DocumentStatus.AcceptedWithObservations;

    private static bool IsPending(DocumentReportRow document) => document.Status is DocumentStatus.SubmissionPending or DocumentStatus.Sent or DocumentStatus.SubmissionError;

    private static PanelDocument MapDocument(DocumentReportRow c) => new(c.PublicId, c.DocumentType, $"{c.Series}-{c.Number:00000000}", c.IssueDate, c.CustomerName, c.CustomerDocumentNumber, c.Currency, c.Total, c.Status)
    {
        NameType = DocumentTexts.Type(c.DocumentType)
    };

    private static SaleReportRow MapReportRow(DocumentReportRow c) => new(c.IssueDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), c.DocumentType, $"{c.Series}-{c.Number:00000000}", c.CustomerName, c.CustomerDocumentNumber, c.Currency, c.Total, c.Status, c.SunatMessage)
    {
        PublicId = c.PublicId,
        NameType = DocumentTexts.Type(c.DocumentType),
        NameStatus = DocumentTexts.Status(c.Status),
        NetAmount = IsAccepted(c) ? Net(c) : 0m,
        ModifiedDocument = c.ModifiedDocument
    };

    /// <summary>Importe con signo: la nota de crédito resta.</summary>
    /// <param name="c">Comprobante.</param>
    /// <returns>El importe.</returns>
    private static decimal Net(DocumentReportRow c) => DocumentTexts.NetAmount(c.DocumentType, c.Total);

    private static List<PanelAlert> CreateAlerts(IReadOnlyList<DocumentReportRow> documents, DateTime? certificateExpiresAt, DateOnly today)
    {
        var alerts = new List<PanelAlert>();
        var rejectedItems = documents.Count(c => c.Status == DocumentStatus.Rejected);
        var pendingItems = documents.Count(IsPending);
        if (rejectedItems > 0)
        {
            alerts.Add(new PanelAlert("error", AppResponseMessages.DashboardAlerts.RejectedTitle, AppResponseMessages.DashboardAlerts.Rejected(rejectedItems), Path(documents.Where(c => c.Status == DocumentStatus.Rejected), "Rejected"), AppResponseCodes.Messages.DashboardAlerts.RejectedTitle, AppResponseCodes.Messages.DashboardAlerts.Rejected));
        }
        if (pendingItems > 0)
        {
            alerts.Add(new PanelAlert("warning", AppResponseMessages.DashboardAlerts.PendingTitle, AppResponseMessages.DashboardAlerts.Pending(pendingItems), Path(documents.Where(IsPending), "SubmissionPending"), AppResponseCodes.Messages.DashboardAlerts.PendingTitle, AppResponseCodes.Messages.DashboardAlerts.Pending));
        }
        if (certificateExpiresAt is { } expires)
        {
            var days = DateOnly.FromDateTime(expires).DayNumber - today.DayNumber;
            if (days is >= 0 and <= CertificateAlertDays)
            {
                alerts.Add(new PanelAlert("warning", AppResponseMessages.DashboardAlerts.CertificateTitle, AppResponseMessages.DashboardAlerts.CertificateExpiresAt(days), "/settings/certificate", AppResponseCodes.Messages.DashboardAlerts.CertificateTitle, AppResponseCodes.Messages.DashboardAlerts.CertificateExpiresAt));
            }
        }
        return alerts;
    }

    /// <summary>
    /// Listado al que lleva una alerta: el del tipo con más comprobantes en esa situación, ya filtrado por estado
    /// (antes iba siempre a facturas o a boletas aunque fueran notas).
    /// </summary>
    /// <param name="affectedItems">Comprobantes de la alerta.</param>
    /// <param name="status">Estado para el filtro del listado.</param>
    /// <returns>La ruta.</returns>
    private static string Path(IEnumerable<DocumentReportRow> affectedItems, string status)
    {
        var type = affectedItems.GroupBy(c => c.DocumentType).OrderByDescending(g => g.Count()).Select(g => g.Key).FirstOrDefault();
        var list = type switch
        {
            DocumentType.Receipt => "receipts",
            DocumentType.CreditNote => "credit-notes",
            DocumentType.DebitNote => "debit-notes",
            _ => "invoices"
        };
        return $"/sales/documents/{list}?status={status}";
    }

    private static string Escape(string value) => $"\"{(value ?? string.Empty).Replace("\"", "\"\"")}\"";
}