using System.Security.Cryptography.X509Certificates;

using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.Secrets;
using InvoiceSystemPE.Infrastructure.Storage;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace InvoiceSystemPE.IntegrationTests.Infraestructura;

/// <summary>
/// Archivos en disco y credenciales SUNAT (beta y producción con secretos de la configuración).
/// </summary>
[TestFixture]
public class AlmacenamientoYCredencialesTests
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Guarda_y_lee_archivos_sin_salir_de_la_carpeta_raiz()
    {
        var carpeta = Path.Combine(Path.GetTempPath(), $"isp-alm-{Guid.NewGuid():N}");
        var almacenamiento = new AlmacenamientoLocal(Options.Create(new OpcionesAlmacenamiento { RutaLocal = carpeta }));
        try
        {
            await almacenamiento.GuardarAsync("20123456789/2027/01/a.xml", [1, 2, 3]);

            Assert.Multiple(async () =>
            {
                Assert.That(await almacenamiento.LeerAsync("20123456789/2027/01/a.xml"), Is.EqualTo(new byte[] { 1, 2, 3 }));
                Assert.That(await almacenamiento.LeerAsync("20123456789/2027/01/no-existe.xml"), Is.Null);
                Assert.That(() => almacenamiento.LeerAsync("../fuera.xml"), Throws.ArgumentException);
                Assert.That(() => almacenamiento.GuardarAsync(Path.Combine(Path.GetTempPath(), "x.xml"), [1]), Throws.ArgumentException);
            });
        }
        finally
        {
            Directory.Delete(carpeta, recursive: true);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void El_certificado_de_prueba_lleva_el_RUC_y_clave_privada()
    {
        using var certificado = CertificadoPrueba.Crear("20123456789", "EMPRESA S.A.C.");

        Assert.Multiple(() =>
        {
            Assert.That(certificado.HasPrivateKey, Is.True);
            Assert.That(certificado.Subject, Does.Contain("OU=20123456789"));
            Assert.That(certificado.NotAfter, Is.GreaterThan(DateTime.Now.AddMonths(11)));
        });
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="secretos">Valor de entrada 'secretos'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static (CredencialesSunatProvider Proveedor, AppDbContext Db) Proveedor(Dictionary<string, string> secretos = null)
    {
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options, new EmpresaActual());
        var configuracion = new ConfigurationBuilder().AddInMemoryCollection(secretos ?? []).Build();
        var proveedor = new CredencialesSunatProvider(db, configuracion, Options.Create(new OpcionesCredencialesBeta { UsuarioSol = "MODDATOS", ClaveSol = "MODDATOS" }),
            new MemoryCache(new MemoryCacheOptions()), NullLogger<CredencialesSunatProvider>.Instance);

        return (proveedor, db);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task En_beta_usa_MODDATOS_y_un_certificado_autofirmado_por_empresa()
    {
        var (proveedor, db) = Proveedor();
        using var _ = db;

        var credenciales = await proveedor.ObtenerAsync(new Empresa { Id = 1, Ruc = "20123456789", RazonSocial = "EMPRESA S.A.C." });
        var otraVez = await proveedor.ObtenerAsync(new Empresa { Id = 1, Ruc = "20123456789", RazonSocial = "EMPRESA S.A.C." });

        Assert.Multiple(() =>
        {
            Assert.That(credenciales!.UsuarioSol, Is.EqualTo("MODDATOS"));
            Assert.That(credenciales.ClaveSol, Is.EqualTo("MODDATOS"));
            Assert.That(credenciales.Certificado.Subject, Does.Contain("20123456789"));
            Assert.That(otraVez!.Certificado, Is.SameAs(credenciales.Certificado), "Se guarda en memoria.");
        });
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task En_produccion_lee_los_secretos_con_los_nombres_guardados()
    {
        using var certificado = CertificadoPrueba.Crear("20123456789", "EMPRESA S.A.C.");
        var pfx = Convert.ToBase64String(certificado.Export(X509ContentType.Pkcs12, "clave-pfx"));
        var (proveedor, db) = Proveedor(new Dictionary<string, string>
        {
            ["empresa-1-sol"] = "ClaveSol123",
            ["empresa-1-certificado"] = pfx,
            ["empresa-1-certificado-clave"] = "clave-pfx"
        });
        using var _ = db;
        var empresa = new Empresa { Id = 1, Ruc = "20123456789", RazonSocial = "EMPRESA S.A.C.", Ambiente = AmbienteSunat.Produccion };

        var sinConfigurar = await proveedor.ObtenerAsync(empresa);
        empresa.Credencial = new EmpresaCredencial { EmpresaId = 1, UsuarioSol = "FACTURA1", SecretoClaveSol = "empresa-1-sol", SecretoCertificado = "empresa-1-certificado" };
        var configuradas = await proveedor.ObtenerAsync(empresa);

        Assert.Multiple(() =>
        {
            Assert.That(sinConfigurar, Is.Null);
            Assert.That(configuradas!.UsuarioSol, Is.EqualTo("FACTURA1"));
            Assert.That(configuradas.ClaveSol, Is.EqualTo("ClaveSol123"));
            Assert.That(configuradas.Certificado.Thumbprint, Is.EqualTo(certificado.Thumbprint));
            Assert.That(configuradas.Certificado.HasPrivateKey, Is.True);
        });
    }
}