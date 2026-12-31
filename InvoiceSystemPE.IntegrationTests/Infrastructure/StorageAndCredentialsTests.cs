using InvoiceSystemPE.Application.Companies;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;
using InvoiceSystemPE.Infrastructure.Secrets;
using InvoiceSystemPE.Infrastructure.Security;
using InvoiceSystemPE.Infrastructure.Storage;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace InvoiceSystemPE.IntegrationTests.Infrastructure;

/// <summary>
/// Archivos en disco, secretos cifrados en la base y credenciales SUNAT (las de la empresa y el respaldo de beta).
/// </summary>
[TestFixture]
public class StorageAndCredentialsTests
{
    /// <summary>La comprobación final en SQL impide publicar una referencia para una empresa desactivada.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Deactivation_during_saved_detects_in_sql()
    {
        var name = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var text = $"Server=(localdb)\\MSSQLLocalDB;Database={name};Integrated Security=true;TrustServerCertificate=true";
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(text).Options;
        var currentCompany = new CurrentCompany();
        await using var db = new AppDbContext(options, currentCompany);
        try
        {
            await db.Database.MigrateAsync();
            var account = new Account { Name = "Cuenta", ContactEmail = "prueba@example.invalid", Active = true };
            var company = new Company { Account = account, Ruc = "20123456789", LegalName = "Empresa", Address = "Dirección", Department = "Lima", Province = "Lima", District = "Lima", Ubigeo = "150101", Active = true };
            db.Companies.Add(company);
            await db.SaveChangesAsync();
            currentCompany.Set(company.Id);
            var store = new FakeStore([])
            {
                OnSave = async secret =>
            {
                if (secret.EndsWith("-pfx-password", StringComparison.Ordinal))
                {
                    await using var other = new AppDbContext(options, new CurrentCompany());
                    await other.Companies.Where(x => x.Id == company.Id).ExecuteUpdateAsync(x => x.SetProperty(e => e.Active, false));
                }
            }
            };
            var service = new CompanyCredentialService(new CompanyCredentialRepository(db), store, new AuditLogRepository(db, new CustomerWithoutRequest(), TimeProvider.System), TimeProvider.System);
            using var certificate = TestCertificate.Create("20123456789", "EMPRESA S.A.C.");
            var pfx = Convert.ToBase64String(certificate.Export(X509ContentType.Pkcs12, "prueba"));
            var result = await service.SaveAsync(company.Id, new CompanyCredentialData("SOL", "fake-key", pfx, "prueba"));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Status, Is.False);
                Assert.That(await db.CredentialCompanies.IgnoreQueryFilters().AsNoTracking().CountAsync(), Is.Zero);
            }
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
    /// <summary>Una fila incompleta no se presenta como configuración lista para uso.</summary>
    [Test]
    public async Task Credentials_incomplete_not_show_as_configured()
    {
        var currentCompany = new CurrentCompany();
        currentCompany.Set(1);
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options, currentCompany);
        var credential = new CompanyCredential { CompanyId = 1, SolUser = "SOL", SolPasswordSecret = "sol-reference", CertificateExpiresAt = DateTime.UtcNow.AddDays(30) };
        db.CredentialCompanies.Add(credential);
        await db.SaveChangesAsync();
        var service = new CompanyCredentialService(new CompanyCredentialRepository(db), new FakeStore([]), new AuditLogRepository(db, new CustomerWithoutRequest(), TimeProvider.System), TimeProvider.System);

        Assert.That((await service.GetAsync(1)).Value.Configured, Is.False);
        credential.CertificateSecret = "certificate-reference";
        await db.SaveChangesAsync();
        Assert.That((await service.GetAsync(1)).Value.Configured, Is.True);
        credential.CertificateExpiresAt = null;
        await db.SaveChangesAsync();
        Assert.That((await service.GetAsync(1)).Value.Configured, Is.False);
    }

    /// <summary>El límite de bytes también se comprueba después de decodificar Base64.</summary>
    [Test]
    public async Task Certificate_over_the_limit_in_bytes_not_is_accepted()
    {
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options, new CurrentCompany());
        var values = new Dictionary<string, string>();
        var service = new CompanyCredentialService(new CompanyCredentialRepository(db), new FakeStore(values), new AuditLogRepository(db, new CustomerWithoutRequest(), TimeProvider.System), TimeProvider.System);
        var content = Convert.ToBase64String(new byte[CompanyCredentialService.CertificateMaxBytes + 1]);
        Assert.That(content, Has.Length.LessThanOrEqualTo(CompanyCredentialService.CertificateMaxCharacters));

        var result = await service.SaveAsync(1, new CompanyCredentialData("SOL", "fake-key", content, "fake-key"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Status, Is.False);
            Assert.That(result.FieldErrors["base64Certificate"], Does.Contain("100 KB"));
            Assert.That(values, Is.Empty);
        }
    }

    /// <summary>Una entrada que excede el modelo no deja secretos guardados sin referencia.</summary>
    [Test]
    public async Task User_sol_too_long_not_saves_secrets()
    {
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options, new CurrentCompany());
        var values = new Dictionary<string, string>();
        var service = new CompanyCredentialService(new CompanyCredentialRepository(db), new FakeStore(values), new AuditLogRepository(db, new CustomerWithoutRequest(), TimeProvider.System), TimeProvider.System);
        var result = await service.SaveAsync(1, new CompanyCredentialData(new string('A', 21), "fake-key", "fake-content", "fake-key"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Status, Is.False);
            Assert.That(values, Is.Empty);
            Assert.That(await db.CredentialCompanies.CountAsync(), Is.Zero);
        }
    }
    private sealed class FakeStore(Dictionary<string, string> values) : ISecretStore
    {
        public bool FailOnSaveCertificate { get; set; }
        public Func<string, Task> OnSave { get; set; }

        public async Task SaveAsync(string name, string value, CancellationToken cancellationToken = default)
        {
            if (FailOnSaveCertificate && name.EndsWith("-pfx", StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Fallo simulado del almacén.");
            }

            values[name] = value;
            if (OnSave is not null)
            {
                await OnSave(name);
            }
        }

        public Task<string> GetAsync(string name, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(values.GetValueOrDefault(name));
        }

        public Task DeleteAsync(string name, CancellationToken cancellationToken = default)
        {
            values.Remove(name);
            return Task.CompletedTask;
        }
    }

    /// <summary>Los secretos se guardan cifrados: la base nunca tiene el valor legible y se leen, cambian y borran.</summary>
    [Test]
    public async Task Store_in_base_of_data_saves_the_secrets_encrypted()
    {
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options, new CurrentCompany());
        var store = new DatabaseSecretStore(db, new EphemeralDataProtectionProvider());

        await store.SaveAsync("empresa-1-sol", "ClaveSolSecreta");
        var encrypted = (await db.Secrets.AsNoTracking().SingleAsync()).EncryptedValue;
        var read = await store.GetAsync("empresa-1-sol");
        await store.SaveAsync("empresa-1-sol", "NewPassword");
        var changed = await store.GetAsync("empresa-1-sol");
        var nonexistent = await store.GetAsync("does-not-exist");
        await store.DeleteAsync("empresa-1-sol");
        await store.DeleteAsync("does-not-exist");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(System.Text.Encoding.UTF8.GetString(encrypted), Does.Not.Contain("ClaveSolSecreta"));
            Assert.That(read, Is.EqualTo("ClaveSolSecreta"));
            Assert.That(changed, Is.EqualTo("NewPassword"));
            Assert.That(nonexistent, Is.Null);
            Assert.That(await db.Secrets.CountAsync(), Is.Zero);
        }
    }

    /// <summary>Un valor cifrado copiado a otro nombre (otra empresa) no se puede descifrar.</summary>
    [Test]
    public async Task Store_in_base_of_data_not_decrypts_a_value_copied_to_other_name()
    {
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options, new CurrentCompany());
        var store = new DatabaseSecretStore(db, new EphemeralDataProtectionProvider());
        await store.SaveAsync("empresa-1-sol", "ClaveEmpresa1");
        await store.SaveAsync("empresa-2-sol", "ClaveEmpresa2");
        var secrets = await db.Secrets.OrderBy(s => s.Name).ToListAsync();
        secrets[1].EncryptedValue = secrets[0].EncryptedValue;
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await store.GetAsync("empresa-2-sol"));
    }

    /// <summary>En beta se usan las credenciales que la empresa registró en "Certificado digital", como en producción.</summary>
    [Test]
    public async Task In_beta_uses_the_credentials_registered_by_the_company()
    {
        using var certificate = TestCertificate.Create("20123456789", "EMPRESA S.A.C.");
        var (provider, db) = Provider(new Dictionary<string, string>
        {
            ["sol"] = "moddatos",
            ["cert"] = Convert.ToBase64String(certificate.Export(X509ContentType.Pkcs12, "prueba")),
            ["cert-password"] = "prueba"
        });
        using var _ = db;
        var company = new Company { Id = 1, Ruc = "20123456789", LegalName = "EMPRESA S.A.C.", Environment = SunatEnvironment.Beta, Credential = new CompanyCredential { CompanyId = 1, SolUser = "MODDATOS", SolPasswordSecret = "sol", CertificateSecret = "cert" } };

        var credentials = await provider.GetAsync(company);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(credentials.SolUser, Is.EqualTo("MODDATOS"));
            Assert.That(credentials.SolPassword, Is.EqualTo("moddatos"));
            Assert.That(credentials.Certificate.Thumbprint, Is.EqualTo(certificate.Thumbprint));
            Assert.That(credentials.ReleaseCertificate, Is.True);
        }
    }

    /// <summary>Al reemplazar las credenciales se borran los secretos anteriores.</summary>
    [Test]
    public async Task Replace_credentials_deletes_the_secrets_previous()
    {
        var currentCompany = new CurrentCompany();
        currentCompany.Set(1);
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options, currentCompany);
        var account = new Account { Id = 1, Name = "Cuenta", ContactEmail = "prueba@example.invalid", Active = true };
        db.Companies.Add(new Company { Id = 1, Account = account, Ruc = "20123456789", LegalName = "Empresa", Address = "Dirección", Department = "Lima", Province = "Lima", District = "Lima", Ubigeo = "150101", Active = true });
        await db.SaveChangesAsync();
        var store = new DatabaseSecretStore(db, new EphemeralDataProtectionProvider());
        var service = new CompanyCredentialService(new CompanyCredentialRepository(db), store, new AuditLogRepository(db, new CustomerWithoutRequest(), TimeProvider.System), TimeProvider.System);
        using var certificate = TestCertificate.Create("20123456789", "EMPRESA S.A.C.");
        var pfx = Convert.ToBase64String(certificate.Export(X509ContentType.Pkcs12, "prueba"));

        await service.SaveAsync(1, new CompanyCredentialData("MODDATOS", "moddatos", pfx, "prueba"));
        var second = await service.SaveAsync(1, new CompanyCredentialData("MODDATOS", "other-password", pfx, "prueba"));
        var credential = await db.CredentialCompanies.AsNoTracking().SingleAsync();
        var names = await db.Secrets.AsNoTracking().Select(s => s.Name).ToListAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(second.Status, Is.True);
            Assert.That(names, Is.EquivalentTo([credential.SolPasswordSecret, credential.CertificateSecret, credential.CertificateSecret + "-password"]));
            Assert.That(await store.GetAsync(credential.SolPasswordSecret), Is.EqualTo("other-password"));
        }
    }

    /// <summary>Si la empresa se desactiva durante la escritura externa, no cambia la referencia de credenciales.</summary>
    [Test]
    public async Task Deactivation_during_saved_not_public_credentials()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        var currentCompany = new CurrentCompany();
        currentCompany.Set(1);
        await using var db = new AppDbContext(options, currentCompany);
        var account = new Account { Id = 1, Name = "Cuenta", ContactEmail = "prueba@example.invalid", Active = true };
        var company = new Company { Id = 1, Account = account, Ruc = "20123456789", LegalName = "Empresa", Address = "Dirección", Department = "Lima", Province = "Lima", District = "Lima", Ubigeo = "150101", Active = true };
        db.Companies.Add(company);
        await db.SaveChangesAsync();
        var store = new FakeStore([])
        {
            OnSave = async name =>
        {
            if (name.EndsWith("-pfx-password", StringComparison.Ordinal))
            {
                company.Active = false;
                await db.SaveChangesAsync();
            }
        }
        };
        var service = new CompanyCredentialService(new CompanyCredentialRepository(db), store, new AuditLogRepository(db, new CustomerWithoutRequest(), TimeProvider.System), TimeProvider.System);
        using var certificate = TestCertificate.Create("20123456789", "EMPRESA S.A.C.");
        var pfx = Convert.ToBase64String(certificate.Export(X509ContentType.Pkcs12, "prueba"));
        var result = await service.SaveAsync(1, new CompanyCredentialData("SOL", "fake-key", pfx, "prueba"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Status, Is.False);
            Assert.That(await db.CredentialCompanies.AsNoTracking().CountAsync(), Is.Zero);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Saves_and_reads_files_without_exit_of_the_folder_root()
    {
        var folder = Path.Combine(Path.GetTempPath(), $"isp-alm-{Guid.NewGuid():N}");
        var storage = new LocalFileStorage(Options.Create(new FileStorageOptions { LocalPath = folder }));
        try
        {
            await storage.SaveAsync("20123456789/2027/01/a.xml", [1, 2, 3]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(await storage.ReadAsync("20123456789/2027/01/a.xml"), Is.EqualTo(new byte[] { 1, 2, 3 }));
                Assert.That(await storage.ReadAsync("20123456789/2027/01/does-not-exist.xml"), Is.Null);
                await Assert.ThatAsync(() => storage.ReadAsync("../fuera.xml"), Throws.ArgumentException);
                await Assert.ThatAsync(() => storage.SaveAsync(Path.Combine(Path.GetTempPath(), "x.xml"), [1]), Throws.ArgumentException);
            }
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void The_certificate_of_test_carries_the_ruc_and_password_private()
    {
        using var certificate = TestCertificate.Create("20123456789", "EMPRESA S.A.C.");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(certificate.HasPrivateKey, Is.True);
            Assert.That(certificate.Subject, Does.Contain("OU=20123456789"));
            Assert.That(certificate.NotAfter, Is.GreaterThan(DateTime.Now.AddMonths(11)));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="secrets">Valor de entrada 'secrets'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static (SunatCredentialProvider Provider, AppDbContext Db) Provider(Dictionary<string, string> secrets = null)
    {
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options, new CurrentCompany());
        var store = new FakeStore(secrets ?? []);
        var provider = new SunatCredentialProvider(db, store, Options.Create(new BetaCredentialOptions { SolUser = "MODDATOS", SolPassword = "MODDATOS" }),
            new MemoryCache(new MemoryCacheOptions()), NullLogger<SunatCredentialProvider>.Instance, TimeProvider.System);

        return (provider, db);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task In_beta_uses_moddatos_and_a_certificate_self_signed_by_company()
    {
        var (provider, db) = Provider();
        using var _ = db;

        var credentials = await provider.GetAsync(new Company { Id = 1, Ruc = "20123456789", LegalName = "EMPRESA S.A.C." });
        var otherTime = await provider.GetAsync(new Company { Id = 1, Ruc = "20123456789", LegalName = "EMPRESA S.A.C." });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(credentials.SolUser, Is.EqualTo("MODDATOS"));
            Assert.That(credentials.SolPassword, Is.EqualTo("MODDATOS"));
            Assert.That(credentials.Certificate.Subject, Does.Contain("20123456789"));
            Assert.That(credentials.ReleaseCertificate, Is.False);
            Assert.That(otherTime.Certificate, Is.SameAs(credentials.Certificate), "Se guarda en memoria.");
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task In_production_reads_the_secrets_with_the_names_saved()
    {
        using var certificate = TestCertificate.Create("20123456789", "EMPRESA S.A.C.");
        var pfx = Convert.ToBase64String(certificate.Export(X509ContentType.Pkcs12, "pfx-password"));
        var (provider, db) = Provider(new Dictionary<string, string>
        {
            ["empresa-1-sol"] = "ClaveSol123",
            ["empresa-1-certificado"] = pfx,
            ["empresa-1-certificado-password"] = "pfx-password"
        });
        using var _ = db;
        var company = new Company { Id = 1, Ruc = "20123456789", LegalName = "EMPRESA S.A.C.", Environment = SunatEnvironment.Production };

        var withoutConfigure = await provider.GetAsync(company);
        company.Credential = new CompanyCredential { CompanyId = 1, SolUser = "FACTURA1", SolPasswordSecret = "empresa-1-sol", CertificateSecret = "empresa-1-certificado" };
        var configuredItems = await provider.GetAsync(company);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(withoutConfigure, Is.Null);
            Assert.That(configuredItems.SolUser, Is.EqualTo("FACTURA1"));
            Assert.That(configuredItems.SolPassword, Is.EqualTo("ClaveSol123"));
            Assert.That(configuredItems.Certificate.Thumbprint, Is.EqualTo(certificate.Thumbprint));
            Assert.That(configuredItems.Certificate.HasPrivateKey, Is.True);
            Assert.That(configuredItems.ReleaseCertificate, Is.True);
        }
    }

    /// <summary>El reemplazo de secretos se refleja en la siguiente lectura sin esperar una caché local.</summary>
    [Test]
    public async Task Rotation_of_credentials_reads_from_the_store()
    {
        using var first = TestCertificate.Create("20123456789", "EMPRESA S.A.C.");
        using var second = TestCertificate.Create("20123456789", "EMPRESA S.A.C.");
        var secrets = new Dictionary<string, string> { ["sol"] = "old-password", ["cert"] = Convert.ToBase64String(first.Export(X509ContentType.Pkcs12, "prueba")), ["cert-password"] = "prueba" };
        var (provider, db) = Provider(secrets);
        using var _ = db;
        var company = new Company { Id = 1, Ruc = "20123456789", LegalName = "EMPRESA S.A.C.", Environment = SunatEnvironment.Production, Credential = new CompanyCredential { CompanyId = 1, SolUser = "FACTURA1", SolPasswordSecret = "sol", CertificateSecret = "cert" } };
        var previous = await provider.GetAsync(company);
        secrets["sol"] = "new-password";
        secrets["cert"] = Convert.ToBase64String(second.Export(X509ContentType.Pkcs12, "prueba"));
        var current = await provider.GetAsync(company);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(previous.SolPassword, Is.EqualTo("old-password"));
            Assert.That(current.SolPassword, Is.EqualTo("new-password"));
            Assert.That(current.Certificate.Thumbprint, Is.EqualTo(second.Thumbprint));
        }
        Assert.That(current.Certificate.Thumbprint, Is.Not.EqualTo(previous.Certificate.Thumbprint));
    }

    /// <summary>Una escritura interrumpida no reemplaza las referencias activas de la empresa.</summary>
    [Test]
    public async Task Replacement_incomplete_not_mix_the_credentials_active()
    {
        var currentCompany = new CurrentCompany();
        currentCompany.Set(1);
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options, currentCompany);
        var account = new Account { Id = 1, Name = "Cuenta", ContactEmail = "prueba@example.invalid", Active = true };
        db.Companies.Add(new Company { Id = 1, Account = account, Ruc = "20123456789", LegalName = "Empresa", Address = "Dirección", Department = "Lima", Province = "Lima", District = "Lima", Ubigeo = "150101", Active = true });
        await db.SaveChangesAsync();
        var values = new Dictionary<string, string>();
        var store = new FakeStore(values);
        var service = new CompanyCredentialService(new CompanyCredentialRepository(db), store, new AuditLogRepository(db, new CustomerWithoutRequest(), TimeProvider.System), TimeProvider.System);
        using var certificate = TestCertificate.Create("20123456789", "EMPRESA S.A.C.");
        var pfx = Convert.ToBase64String(certificate.Export(X509ContentType.Pkcs12, "prueba"));
        var first = await service.SaveAsync(1, new CompanyCredentialData("SOL1", "old-password", pfx, "prueba"));
        Assert.That(first.Status, Is.True);
        var previousReference = (await db.CredentialCompanies.SingleAsync()).SolPasswordSecret;
        store.FailOnSaveCertificate = true;

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await service.SaveAsync(1, new CompanyCredentialData("SOL2", "new-password", pfx, "prueba")));
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await db.CredentialCompanies.SingleAsync()).SolPasswordSecret, Is.EqualTo(previousReference));
            Assert.That((await db.CredentialCompanies.SingleAsync()).SolUser, Is.EqualTo("SOL1"));
            Assert.That(values[previousReference], Is.EqualTo("old-password"));
        }
    }

    /// <summary>No se guardan certificados vencidos o cuya vigencia todavía no comenzó.</summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task Certificate_outside_of_validity_not_modifies_secrets(bool future)
    {
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options, new CurrentCompany());
        var values = new Dictionary<string, string>();
        var service = new CompanyCredentialService(new CompanyCredentialRepository(db), new FakeStore(values), new AuditLogRepository(db, new CustomerWithoutRequest(), TimeProvider.System), TimeProvider.System);
        using var password = RSA.Create(2048);
        var request = new CertificateRequest("CN=Prueba", password, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var start = future ? DateTimeOffset.UtcNow.AddDays(1) : DateTimeOffset.UtcNow.AddDays(-10);
        var end = future ? start.AddDays(10) : DateTimeOffset.UtcNow.AddDays(-1);
        using var certificate = request.CreateSelfSigned(start, end);
        var pfx = Convert.ToBase64String(certificate.Export(X509ContentType.Pkcs12, "prueba"));

        var result = await service.SaveAsync(1, new CompanyCredentialData("SOL", "fake-key", pfx, "prueba"));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Status, Is.False);
            Assert.That(values, Is.Empty);
        }
    }

    /// <summary>Un certificado vencido en el almacén no se entrega para firmar.</summary>
    [Test]
    public async Task Certificate_expired_in_store_not_uses()
    {
        using var password = RSA.Create(2048);
        var request = new CertificateRequest("CN=Prueba", password, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-10), DateTimeOffset.UtcNow.AddDays(-1));
        var secrets = new Dictionary<string, string> { ["sol"] = "fake-key", ["cert"] = Convert.ToBase64String(certificate.Export(X509ContentType.Pkcs12, "prueba")), ["cert-password"] = "prueba" };
        var (provider, db) = Provider(secrets);
        using var _ = db;
        var company = new Company { Id = 1, Environment = SunatEnvironment.Production, Credential = new CompanyCredential { CompanyId = 1, SolUser = "SOL", SolPasswordSecret = "sol", CertificateSecret = "cert" } };

        Assert.That(await provider.GetAsync(company), Is.Null);
    }
}