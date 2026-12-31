using InvoiceSystemPE.Application.Panel;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.UnitTests.Panel;

/// <summary>Comprueba la trazabilidad de las alertas del panel.</summary>
[TestFixture]
public sealed class PanelMessagesTests
{
    /// <summary>Los textos variables mantienen códigos estables en la respuesta del servicio.</summary>
    [Test]
    public async Task Alerts_of_documents_include_codes()
    {
        var service = new PanelService(new FakePanel(), null, null, null, TimeProvider.System);

        var result = await service.GetCompanyAsync(1);
        var rejected = result.Value.Alerts.Single(alert => alert.Type == "error");
        var pending = result.Value.Alerts.Single(alert => alert.Type == "warning");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(rejected.TitleCode, Is.EqualTo(AppResponseCodes.Messages.DashboardAlerts.RejectedTitle));
            Assert.That(rejected.MessageCode, Is.EqualTo(AppResponseCodes.Messages.DashboardAlerts.Rejected));
            Assert.That(pending.TitleCode, Is.EqualTo(AppResponseCodes.Messages.DashboardAlerts.PendingTitle));
            Assert.That(pending.MessageCode, Is.EqualTo(AppResponseCodes.Messages.DashboardAlerts.Pending));
        }
    }

    private sealed class FakePanel : IPanelRepository
    {
        public Task<IReadOnlyList<DocumentReportRow>> ListDocumentsAsync(int companyId, DateTime from, DateTime untilExclusive, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<DocumentReportRow> documents =
            [
                new(Guid.NewGuid(), "01", "F001", 1, DateTime.UtcNow, "Cliente", "20131312955", "PEN", 10m, DocumentStatus.Rejected, null),
                new(Guid.NewGuid(), "03", "B001", 1, DateTime.UtcNow, "Cliente", "12345678", "PEN", 10m, DocumentStatus.SubmissionPending, null)
            ];
            return Task.FromResult(documents);
        }

        public Task<IReadOnlyList<MulticompanySummaryRow>> ListMulticompanySummaryAsync(Guid userPublicId, DateTime from, DateTime untilExclusive, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task<IReadOnlyList<ExpiringCertificate>> ExpiringCertificatesAsync(DateTime from, DateTime until, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task<IReadOnlyList<SaleRecordRow>> ListSaleRecordAsync(int companyId, DateTime from, DateTime untilExclusive, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }
    }
}