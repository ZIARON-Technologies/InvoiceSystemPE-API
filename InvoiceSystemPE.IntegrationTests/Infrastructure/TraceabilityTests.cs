using InvoiceSystemPE.Application.Traceability;
using InvoiceSystemPE.Common.Observability;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Interceptors;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;
using InvoiceSystemPE.Infrastructure.Observability;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.IntegrationTests.Infrastructure;

/// <summary>Auditoría, consulta administrativa y eventos técnicos.</summary>
[TestFixture]
public sealed class TraceabilityTests
{
    private static readonly string[] ErrorQuery = ["result", "size"];

    /// <summary>
    /// La cola se llena, descarta sin bloquear y, deshabilitada, no registra.
    /// </summary>
    [Test]
    public void Queue_fills_discards_without_block_and_disabled_not_records()
    {
        var queue = new TechnicalEventQueue(new ObservabilityOptions { QueueCapacity = 1 });
        var off = new TechnicalEventQueue(new ObservabilityOptions { RegisterEvents = false });
        using (Assert.EnterMultipleScope())
        {
            Assert.That(queue.Register(new TechnicalEvent { Source = "api", Type = "x" }), Is.True);
            Assert.That(queue.Register(new TechnicalEvent { Source = "api", Type = "x" }), Is.False);
            Assert.That(off.Register(new TechnicalEvent { Source = "api", Type = "x" }), Is.False);
        }
    }

    /// <summary>
    /// Los errores del navegador se depuran y la identidad no sale del cuerpo.
    /// </summary>
    [Test]
    public void Errors_of_browser_purge_and_the_identity_not_sale_of_body()
    {
        var events = new ListEvents();
        var service = new ClientErrorService(events, TimeProvider.System);
        var user = Guid.NewGuid();
        var jwt = "eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiIxMjM0NTY3ODkwIn0.firmaFirmaFirma";
        var error = new ClientError("error", $"Falló con {jwt} para ana@example.com y tarjeta 4111 1111 1111 1111\u0007", "/documents?token=abc#token=xyz", "at x (main.js:1)", "1.2.3", "id<script>");

        var result = service.Receive(error, user, null);

        var eventItem = events.List.Single();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Status, Is.True);
            Assert.That(eventItem.Message, Does.Not.Contain(jwt).And.Not.Contain("ana@example.com").And.Not.Contain("4111"));
            Assert.That(eventItem.Message.Any(char.IsControl), Is.False);
            Assert.That(eventItem.Path, Is.EqualTo("/documents"));
            Assert.That(eventItem.Correlation, Is.Null);
            Assert.That(eventItem.UserPublicId, Is.EqualTo(user));
            Assert.That(eventItem.Source, Is.EqualTo(TechnicalEvents.BrowserSource));
            Assert.That(service.Receive(error with { Type = "otro" }, null, null).Status, Is.False);
            Assert.That(service.Receive(error with { Message = " " }, null, null).Status, Is.False);
            Assert.That(ClientErrorService.Purge(new string('a', 900), 500), Has.Length.LessThanOrEqualTo(500));
        }
    }

    /// <summary>
    /// El interceptor completa el resultado, la traza y la IP de la auditoría.
    /// </summary>
    [Test]
    public async Task Interceptor_complete_result_tracking_and_ip_of_the_audit()
    {
        var customer = new FixedCustomer { Ip = "10.0.0.1", Correlation = "seguimiento-1" };
        var options = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString())
            .AddInterceptors(new CompleteAuditInterceptor(customer)).Options;
        await using var db = new AppDbContext(options, new CurrentCompany());
        db.Audits.Add(new AuditLog { Action = "prueba", Date = DateTime.UtcNow });
        await db.SaveChangesAsync();

        var saved = await db.Audits.SingleAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(saved.Result, Is.EqualTo(AuditResults.Success));
            Assert.That(saved.Correlation, Is.EqualTo("seguimiento-1"));
            Assert.That(saved.Ip, Is.EqualTo("10.0.0.1"));
        }
    }

    /// <summary>
    /// La consulta de la empresa solo ve su empresa, oculta la IP y queda auditada.
    /// </summary>
    [Test]
    public async Task Query_of_company_only_sees_its_company_hides_ip_and_remains_audited()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString(), x => x.EnableNullChecks(false)).Options;
        await using var db = new AppDbContext(options, new CurrentCompany());
        var now = DateTime.UtcNow;
        var account = new Account { Id = 1, Active = true };
        var aCompany = new Company { Id = 10, Account = account, Ruc = "20100000001" };
        var bCompany = new Company { Id = 11, Account = account, Ruc = "20100000002" };
        db.AddRange(account, aCompany, bCompany,
            new AuditLog { Action = "document.issued", CompanyId = 10, Date = now.AddHours(-1), Ip = "10.0.0.1", Result = AuditResults.Success },
            new AuditLog { Action = "document.issued", CompanyId = 11, Date = now.AddHours(-1), Ip = "10.0.0.2", Result = AuditResults.Success },
            new AuditLog { Action = "access.denied", CompanyId = 10, Date = now.AddDays(-30), Result = AuditResults.Denied });
        await db.SaveChangesAsync();
        var audit = new AuditLogRepository(db, new FixedCustomer(), TimeProvider.System);
        var service = new AuditQueryService(new AuditQueryRepository(db), audit, TimeProvider.System);

        var page = await service.ListCompanyAsync(10, new AuditQuery(account.PublicId, bCompany.PublicId, null, "document.", null, null, null, null, 1, 10));
        var longRange = await service.ListCompanyAsync(10, new AuditQuery(null, null, null, null, null, now.AddDays(-200), now, null, 1, 10));
        var invalidSize = await service.ListPlatformAsync(new AuditQuery(null, null, null, null, "otro", null, null, null, 1, 500));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(page.Status, Is.True);
            Assert.That(page.Value.Items, Has.Count.EqualTo(1));
            Assert.That(page.Value.Items[0].RucCompany, Is.EqualTo("20100000001"));
            Assert.That(page.Value.Items[0].Ip, Is.Null);
            Assert.That(page.Value.NextHas, Is.False);
            Assert.That(longRange.Status, Is.False);
            Assert.That(invalidSize.FieldErrors.Keys, Is.SupersetOf(ErrorQuery));
            Assert.That(await db.Audits.CountAsync(x => x.Action == AuditActions.QueriedCompanyAudit && x.CompanyId == 10), Is.EqualTo(1));
        }
    }

    /// <summary>
    /// La consulta de la plataforma filtra por empresa y pagina sin contar.
    /// </summary>
    [Test]
    public async Task Query_of_platform_filters_by_company_and_page_without_count()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString(), x => x.EnableNullChecks(false)).Options;
        await using var db = new AppDbContext(options, new CurrentCompany());
        var now = DateTime.UtcNow;
        var account = new Account { Id = 1, Active = true };
        var company = new Company { Id = 10, Account = account, Ruc = "20100000001" };
        db.AddRange(account, company);
        for (var i = 0; i < 3; i++)
        {
            db.Add(new AuditLog { Action = "series.created", CompanyId = 10, Date = now.AddMinutes(-i), Result = AuditResults.Success });
        }

        db.Add(new TechnicalEvent { Date = now, Source = TechnicalEvents.WorkerSource, Type = TechnicalEvents.FailedWork, Path = "sunat" });
        await db.SaveChangesAsync();
        var service = new AuditQueryService(new AuditQueryRepository(db), new AuditLogRepository(db, new FixedCustomer(), TimeProvider.System), TimeProvider.System);

        var first = await service.ListPlatformAsync(new AuditQuery(null, company.PublicId, null, "series.", null, null, null, null, 1, 2));
        var nonexistent = await service.ListPlatformAsync(new AuditQuery(null, Guid.NewGuid(), null, null, null, null, null, null, 1, 10));
        var events = await service.ListEventsAsync(new TechnicalEventQuery(TechnicalEvents.WorkerSource, null, null, null, null, 1, 10));
        var invalidSource = await service.ListEventsAsync(new TechnicalEventQuery("otro", null, null, null, null, 1, 10));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first.Value.Items, Has.Count.EqualTo(2));
            Assert.That(first.Value.NextHas, Is.True);
            Assert.That(nonexistent.Value.Items, Is.Empty);
            Assert.That(events.Value.Items.Single().Path, Is.EqualTo("sunat"));
            Assert.That(invalidSource.Status, Is.False);
            Assert.That(await db.Audits.CountAsync(x => x.Action == AuditActions.QueriedAudit), Is.EqualTo(2));
            Assert.That(await db.Audits.CountAsync(x => x.Action == AuditActions.QueriedTechnicalEvents), Is.EqualTo(1));
        }
    }

    private sealed class ListEvents : ITechnicalEventLog
    {
        public List<TechnicalEvent> List { get; } = [];

        public bool Register(TechnicalEvent eventItem)
        {
            List.Add(eventItem);
            return true;
        }
    }

    private sealed class FixedCustomer : ICurrentClient
    {
        public string Ip { get; init; }

        public string Browser => null;

        public string Correlation { get; init; }

        public Guid? UserPublicId => null;
    }
}