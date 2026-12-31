using InvoiceSystemPE.Application.Panel;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.UnitTests.Panel;

/// <summary>Ventas del panel y del reporte: la nota de crédito resta, los dólares van aparte y los filtros se aplican.</summary>
[TestFixture]
public sealed class SalesPanelTests
{
    /// <summary>27/12/2026 10:00 en Lima (15:00 UTC).</summary>
    private static readonly DateTimeOffset Now = new(2026, 12, 27, 15, 0, 0, TimeSpan.Zero);

    /// <summary>Hoy, ayer, mes y por tipo con nota de crédito, anulado, rechazado y dólares.</summary>
    [Test]
    public async Task Panel_subtracts_the_notes_of_credit_and_separates_the_dollars()
    {
        var service = new PanelService(new FakePanel(), null, null, null, new Clock());

        var panel = (await service.GetCompanyAsync(1)).Value;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(panel.TodaySales, Is.EqualTo(50m));
            Assert.That(panel.YesterdaySales, Is.EqualTo(100m + 800m - 100m), "La nota de crédito de ayer resta.");
            Assert.That(panel.MonthSales, Is.EqualTo(850m));
            Assert.That(panel.DollarsMonthSales, Is.EqualTo(20m));
            Assert.That(panel.Voided, Is.EqualTo(1));
            Assert.That(panel.Rejected, Is.EqualTo(1));
            Assert.That(panel.ByType.Single(t => t.DocumentType == "07").Quantity, Is.EqualTo(1));
            Assert.That(panel.LastDocuments[0].NameType, Is.EqualTo("Boleta electrónica"));
            Assert.That(panel.Alerts.Single(a => a.Type == "error").Path, Is.EqualTo("/sales/documents/invoices?status=Rejected"));
        }
    }

    /// <summary>El reporte filtra por tipo y estado y da el importe neto de cada fila.</summary>
    [Test]
    public async Task Report_filters_by_type_and_status_with_amount_net()
    {
        var service = new PanelService(new FakePanel(), null, null, null, new Clock());

        var notes = (await service.GetSaleReportAsync(1, new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 27), new SaleReportFilter("07"))).Value;
        var acceptedItems = (await service.GetSaleReportAsync(1, new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 27), new SaleReportFilter(Status: DocumentStatus.Accepted))).Value;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(notes.Documents.Single().NetAmount, Is.EqualTo(-100m));
            Assert.That(notes.Documents.Single().NameType, Is.EqualTo("Nota de crédito electrónica"));
            Assert.That(notes.AcceptedTotal, Is.EqualTo(-100m));
            Assert.That(acceptedItems.Documents, Has.Count.EqualTo(5));
            Assert.That(acceptedItems.Documents.Select(f => f.NameStatus).Distinct(), Is.EquivalentTo(["Aceptado", "Aceptado con observaciones"]), "\"Aceptado\" incluye con observaciones.");
        }
    }

    /// <summary>Reloj fijo.</summary>
    private sealed class Clock : TimeProvider
    {
        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        /// <returns>El resultado de la operación.</returns>
        public override DateTimeOffset GetUtcNow() => Now;
    }

    /// <summary>Comprobantes de prueba (fechas en hora de Perú).</summary>
    private sealed class FakePanel : IPanelRepository
    {
        public Task<IReadOnlyList<DocumentReportRow>> ListDocumentsAsync(int companyId, DateTime from, DateTime untilExclusive, CancellationToken cancellationToken = default)
        {
            // Hora de Perú, como guarda la API la fecha de emisión (sin zona).
            var today = new DateTime(2026, 12, 27, 9, 0, 0, DateTimeKind.Unspecified);
            var yesterday = today.AddDays(-1);
            IReadOnlyList<DocumentReportRow> documents =
            [
                new(Guid.NewGuid(), "03", "B001", 3, today, "Cliente", "-", "PEN", 50m, DocumentStatus.Accepted, null),
                new(Guid.NewGuid(), "07", "FC01", 1, yesterday.AddHours(2), "Cliente", "20100000009", "PEN", 100m, DocumentStatus.Accepted, null) { ModifiedDocument = "F001-00000001" },
                new(Guid.NewGuid(), "01", "F001", 1, yesterday, "Cliente", "20100000009", "PEN", 100m, DocumentStatus.Accepted, null),
                new(Guid.NewGuid(), "03", "B001", 2, yesterday, "Cliente", "12345678", "PEN", 800m, DocumentStatus.Accepted, null),
                new(Guid.NewGuid(), "01", "F001", 2, yesterday, "Cliente", "20100000009", "USD", 20m, DocumentStatus.AcceptedWithObservations, null),
                new(Guid.NewGuid(), "01", "F001", 3, yesterday, "Cliente", "20100000009", "PEN", 300m, DocumentStatus.Voided, null),
                new(Guid.NewGuid(), "01", "F001", 4, yesterday, "Cliente", "20100000009", "PEN", 70m, DocumentStatus.Rejected, null)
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