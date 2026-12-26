using InvoiceSystemPE.Application.Empresas;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;
using InvoiceSystemPE.Infrastructure.Secrets;
using InvoiceSystemPE.Infrastructure.Seguridad;
using InvoiceSystemPE.Infrastructure.Storage;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace InvoiceSystemPE.IntegrationTests.Infraestructura;

/// <summary>
/// Archivos en disco, secretos cifrados en la base y credenciales SUNAT (las de la empresa y el respaldo de beta).
/// </summary>
[TestFixture]
public class AlmacenamientoYCredencialesTests
{
    /// <summary>La comprobación final en SQL impide publicar una referencia para una empresa desactivada.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Desactivacion_durante_guardado_se_detecta_en_sql()
    {
        var nombre = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var cadena = $"Server=(localdb)\\MSSQLLocalDB;Database={nombre};Integrated Security=true;TrustServerCertificate=true";
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(cadena).Options;
        var empresaActual = new EmpresaActual();
        await using var db = new AppDbContext(opciones, empresaActual);
        try
        {
            await db.Database.MigrateAsync();
            var cuenta = new Cuenta { Nombre = "Cuenta", CorreoContacto = "prueba@example.invalid", Activo = true };
            var empresa = new Empresa { Cuenta = cuenta, Ruc = "20123456789", RazonSocial = "Empresa", Direccion = "Dirección", Departamento = "Lima", Provincia = "Lima", Distrito = "Lima", Ubigeo = "150101", Activo = true };
            db.Empresas.Add(empresa);
            await db.SaveChangesAsync();
            empresaActual.Establecer(empresa.Id);
            var almacen = new AlmacenFalso([])
            {
                AlGuardar = async secreto =>
            {
                if (secreto.EndsWith("-pfx-clave", StringComparison.Ordinal))
                {
                    await using var otro = new AppDbContext(opciones, new EmpresaActual());
                    await otro.Empresas.Where(x => x.Id == empresa.Id).ExecuteUpdateAsync(x => x.SetProperty(e => e.Activo, false));
                }
            }
            };
            var servicio = new CredencialesEmpresaService(new CredencialesEmpresaRepository(db), almacen, new RegistroAuditoriaRepository(db, new ClienteSinSolicitud(), TimeProvider.System), TimeProvider.System);
            using var certificado = CertificadoPrueba.Crear("20123456789", "EMPRESA S.A.C.");
            var pfx = Convert.ToBase64String(certificado.Export(X509ContentType.Pkcs12, "prueba"));
            var resultado = await servicio.GuardarAsync(empresa.Id, new DatosCredencialEmpresa("SOL", "clave-ficticia", pfx, "prueba"));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(resultado.Status, Is.False);
                Assert.That(await db.EmpresasCredenciales.IgnoreQueryFilters().AsNoTracking().CountAsync(), Is.Zero);
            }
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
    /// <summary>Una fila incompleta no se presenta como configuración lista para uso.</summary>
    [Test]
    public async Task Credenciales_incompletas_no_se_muestran_como_configuradas()
    {
        var empresaActual = new EmpresaActual();
        empresaActual.Establecer(1);
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options, empresaActual);
        var credencial = new EmpresaCredencial { EmpresaId = 1, UsuarioSol = "SOL", SecretoClaveSol = "referencia-sol", CertificadoVence = DateTime.UtcNow.AddDays(30) };
        db.EmpresasCredenciales.Add(credencial);
        await db.SaveChangesAsync();
        var servicio = new CredencialesEmpresaService(new CredencialesEmpresaRepository(db), new AlmacenFalso([]), new RegistroAuditoriaRepository(db, new ClienteSinSolicitud(), TimeProvider.System), TimeProvider.System);

        Assert.That((await servicio.ObtenerAsync(1)).Value.Configurada, Is.False);
        credencial.SecretoCertificado = "referencia-certificado";
        await db.SaveChangesAsync();
        Assert.That((await servicio.ObtenerAsync(1)).Value.Configurada, Is.True);
        credencial.CertificadoVence = null;
        await db.SaveChangesAsync();
        Assert.That((await servicio.ObtenerAsync(1)).Value.Configurada, Is.False);
    }

    /// <summary>El límite de bytes también se comprueba después de decodificar Base64.</summary>
    [Test]
    public async Task Certificado_sobre_el_limite_en_bytes_no_es_aceptado()
    {
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options, new EmpresaActual());
        var valores = new Dictionary<string, string>();
        var servicio = new CredencialesEmpresaService(new CredencialesEmpresaRepository(db), new AlmacenFalso(valores), new RegistroAuditoriaRepository(db, new ClienteSinSolicitud(), TimeProvider.System), TimeProvider.System);
        var contenido = Convert.ToBase64String(new byte[CredencialesEmpresaService.BytesMaximosCertificado + 1]);
        Assert.That(contenido, Has.Length.LessThanOrEqualTo(CredencialesEmpresaService.CaracteresMaximosCertificado));

        var resultado = await servicio.GuardarAsync(1, new DatosCredencialEmpresa("SOL", "clave-ficticia", contenido, "clave-ficticia"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Status, Is.False);
            Assert.That(resultado.FieldErrors["certificadoBase64"], Does.Contain("100 KB"));
            Assert.That(valores, Is.Empty);
        }
    }

    /// <summary>Una entrada que excede el modelo no deja secretos guardados sin referencia.</summary>
    [Test]
    public async Task Usuario_sol_demasiado_largo_no_guarda_secretos()
    {
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options, new EmpresaActual());
        var valores = new Dictionary<string, string>();
        var servicio = new CredencialesEmpresaService(new CredencialesEmpresaRepository(db), new AlmacenFalso(valores), new RegistroAuditoriaRepository(db, new ClienteSinSolicitud(), TimeProvider.System), TimeProvider.System);
        var resultado = await servicio.GuardarAsync(1, new DatosCredencialEmpresa(new string('A', 21), "clave-ficticia", "contenido-ficticio", "clave-ficticia"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Status, Is.False);
            Assert.That(valores, Is.Empty);
            Assert.That(await db.EmpresasCredenciales.CountAsync(), Is.Zero);
        }
    }
    private sealed class AlmacenFalso(Dictionary<string, string> valores) : IAlmacenSecretos
    {
        public bool FallarAlGuardarCertificado { get; set; }
        public Func<string, Task> AlGuardar { get; set; }

        public async Task GuardarAsync(string nombre, string valor, CancellationToken cancellationToken = default)
        {
            if (FallarAlGuardarCertificado && nombre.EndsWith("-pfx", StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Fallo simulado del almacén.");
            }

            valores[nombre] = valor;
            if (AlGuardar is not null)
            {
                await AlGuardar(nombre);
            }
        }

        public Task<string> ObtenerAsync(string nombre, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(valores.GetValueOrDefault(nombre));
        }

        public Task EliminarAsync(string nombre, CancellationToken cancellationToken = default)
        {
            valores.Remove(nombre);
            return Task.CompletedTask;
        }
    }

    /// <summary>Los secretos se guardan cifrados: la base nunca tiene el valor legible y se leen, cambian y borran.</summary>
    [Test]
    public async Task Almacen_en_base_de_datos_guarda_los_secretos_cifrados()
    {
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options, new EmpresaActual());
        var almacen = new AlmacenSecretosBaseDatos(db, new EphemeralDataProtectionProvider());

        await almacen.GuardarAsync("empresa-1-sol", "ClaveSolSecreta");
        var cifrado = (await db.Secretos.AsNoTracking().SingleAsync()).ValorCifrado;
        var leido = await almacen.ObtenerAsync("empresa-1-sol");
        await almacen.GuardarAsync("empresa-1-sol", "ClaveNueva");
        var cambiado = await almacen.ObtenerAsync("empresa-1-sol");
        var inexistente = await almacen.ObtenerAsync("no-existe");
        await almacen.EliminarAsync("empresa-1-sol");
        await almacen.EliminarAsync("no-existe");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(System.Text.Encoding.UTF8.GetString(cifrado), Does.Not.Contain("ClaveSolSecreta"));
            Assert.That(leido, Is.EqualTo("ClaveSolSecreta"));
            Assert.That(cambiado, Is.EqualTo("ClaveNueva"));
            Assert.That(inexistente, Is.Null);
            Assert.That(await db.Secretos.CountAsync(), Is.Zero);
        }
    }

    /// <summary>Un valor cifrado copiado a otro nombre (otra empresa) no se puede descifrar.</summary>
    [Test]
    public async Task Almacen_en_base_de_datos_no_descifra_un_valor_copiado_a_otro_nombre()
    {
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options, new EmpresaActual());
        var almacen = new AlmacenSecretosBaseDatos(db, new EphemeralDataProtectionProvider());
        await almacen.GuardarAsync("empresa-1-sol", "ClaveEmpresa1");
        await almacen.GuardarAsync("empresa-2-sol", "ClaveEmpresa2");
        var secretos = await db.Secretos.OrderBy(s => s.Nombre).ToListAsync();
        secretos[1].ValorCifrado = secretos[0].ValorCifrado;
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await almacen.ObtenerAsync("empresa-2-sol"));
    }

    /// <summary>En beta se usan las credenciales que la empresa registró en "Certificado digital", como en producción.</summary>
    [Test]
    public async Task En_beta_usa_las_credenciales_registradas_por_la_empresa()
    {
        using var certificado = CertificadoPrueba.Crear("20123456789", "EMPRESA S.A.C.");
        var (proveedor, db) = Proveedor(new Dictionary<string, string>
        {
            ["sol"] = "moddatos",
            ["cert"] = Convert.ToBase64String(certificado.Export(X509ContentType.Pkcs12, "prueba")),
            ["cert-clave"] = "prueba"
        });
        using var _ = db;
        var empresa = new Empresa { Id = 1, Ruc = "20123456789", RazonSocial = "EMPRESA S.A.C.", Ambiente = AmbienteSunat.Beta, Credencial = new EmpresaCredencial { EmpresaId = 1, UsuarioSol = "MODDATOS", SecretoClaveSol = "sol", SecretoCertificado = "cert" } };

        var credenciales = await proveedor.ObtenerAsync(empresa);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(credenciales.UsuarioSol, Is.EqualTo("MODDATOS"));
            Assert.That(credenciales.ClaveSol, Is.EqualTo("moddatos"));
            Assert.That(credenciales.Certificado.Thumbprint, Is.EqualTo(certificado.Thumbprint));
            Assert.That(credenciales.LiberarCertificado, Is.True);
        }
    }

    /// <summary>Al reemplazar las credenciales se borran los secretos anteriores.</summary>
    [Test]
    public async Task Reemplazar_credenciales_borra_los_secretos_anteriores()
    {
        var empresaActual = new EmpresaActual();
        empresaActual.Establecer(1);
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options, empresaActual);
        var cuenta = new Cuenta { Id = 1, Nombre = "Cuenta", CorreoContacto = "prueba@example.invalid", Activo = true };
        db.Empresas.Add(new Empresa { Id = 1, Cuenta = cuenta, Ruc = "20123456789", RazonSocial = "Empresa", Direccion = "Dirección", Departamento = "Lima", Provincia = "Lima", Distrito = "Lima", Ubigeo = "150101", Activo = true });
        await db.SaveChangesAsync();
        var almacen = new AlmacenSecretosBaseDatos(db, new EphemeralDataProtectionProvider());
        var servicio = new CredencialesEmpresaService(new CredencialesEmpresaRepository(db), almacen, new RegistroAuditoriaRepository(db, new ClienteSinSolicitud(), TimeProvider.System), TimeProvider.System);
        using var certificado = CertificadoPrueba.Crear("20123456789", "EMPRESA S.A.C.");
        var pfx = Convert.ToBase64String(certificado.Export(X509ContentType.Pkcs12, "prueba"));

        await servicio.GuardarAsync(1, new DatosCredencialEmpresa("MODDATOS", "moddatos", pfx, "prueba"));
        var segunda = await servicio.GuardarAsync(1, new DatosCredencialEmpresa("MODDATOS", "otra-clave", pfx, "prueba"));
        var credencial = await db.EmpresasCredenciales.AsNoTracking().SingleAsync();
        var nombres = await db.Secretos.AsNoTracking().Select(s => s.Nombre).ToListAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(segunda.Status, Is.True);
            Assert.That(nombres, Is.EquivalentTo(new[] { credencial.SecretoClaveSol, credencial.SecretoCertificado, credencial.SecretoCertificado + "-clave" }));
            Assert.That(await almacen.ObtenerAsync(credencial.SecretoClaveSol), Is.EqualTo("otra-clave"));
        }
    }

    /// <summary>Si la empresa se desactiva durante la escritura externa, no cambia la referencia de credenciales.</summary>
    [Test]
    public async Task Desactivacion_durante_guardado_no_publica_credenciales()
    {
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        var empresaActual = new EmpresaActual();
        empresaActual.Establecer(1);
        await using var db = new AppDbContext(opciones, empresaActual);
        var cuenta = new Cuenta { Id = 1, Nombre = "Cuenta", CorreoContacto = "prueba@example.invalid", Activo = true };
        var empresa = new Empresa { Id = 1, Cuenta = cuenta, Ruc = "20123456789", RazonSocial = "Empresa", Direccion = "Dirección", Departamento = "Lima", Provincia = "Lima", Distrito = "Lima", Ubigeo = "150101", Activo = true };
        db.Empresas.Add(empresa);
        await db.SaveChangesAsync();
        var almacen = new AlmacenFalso([])
        {
            AlGuardar = async nombre =>
        {
            if (nombre.EndsWith("-pfx-clave", StringComparison.Ordinal))
            {
                empresa.Activo = false;
                await db.SaveChangesAsync();
            }
        }
        };
        var servicio = new CredencialesEmpresaService(new CredencialesEmpresaRepository(db), almacen, new RegistroAuditoriaRepository(db, new ClienteSinSolicitud(), TimeProvider.System), TimeProvider.System);
        using var certificado = CertificadoPrueba.Crear("20123456789", "EMPRESA S.A.C.");
        var pfx = Convert.ToBase64String(certificado.Export(X509ContentType.Pkcs12, "prueba"));
        var resultado = await servicio.GuardarAsync(1, new DatosCredencialEmpresa("SOL", "clave-ficticia", pfx, "prueba"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Status, Is.False);
            Assert.That(await db.EmpresasCredenciales.AsNoTracking().CountAsync(), Is.Zero);
        }
    }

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

            using (Assert.EnterMultipleScope())
            {
                Assert.That(await almacenamiento.LeerAsync("20123456789/2027/01/a.xml"), Is.EqualTo(new byte[] { 1, 2, 3 }));
                Assert.That(await almacenamiento.LeerAsync("20123456789/2027/01/no-existe.xml"), Is.Null);
                await Assert.ThatAsync(() => almacenamiento.LeerAsync("../fuera.xml"), Throws.ArgumentException);
                await Assert.ThatAsync(() => almacenamiento.GuardarAsync(Path.Combine(Path.GetTempPath(), "x.xml"), [1]), Throws.ArgumentException);
            }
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

        using (Assert.EnterMultipleScope())
        {
            Assert.That(certificado.HasPrivateKey, Is.True);
            Assert.That(certificado.Subject, Does.Contain("OU=20123456789"));
            Assert.That(certificado.NotAfter, Is.GreaterThan(DateTime.Now.AddMonths(11)));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="secretos">Valor de entrada 'secretos'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static (CredencialesSunatProvider Proveedor, AppDbContext Db) Proveedor(Dictionary<string, string> secretos = null)
    {
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options, new EmpresaActual());
        var almacen = new AlmacenFalso(secretos ?? []);
        var proveedor = new CredencialesSunatProvider(db, almacen, Options.Create(new OpcionesCredencialesBeta { UsuarioSol = "MODDATOS", ClaveSol = "MODDATOS" }),
            new MemoryCache(new MemoryCacheOptions()), NullLogger<CredencialesSunatProvider>.Instance, TimeProvider.System);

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

        using (Assert.EnterMultipleScope())
        {
            Assert.That(credenciales.UsuarioSol, Is.EqualTo("MODDATOS"));
            Assert.That(credenciales.ClaveSol, Is.EqualTo("MODDATOS"));
            Assert.That(credenciales.Certificado.Subject, Does.Contain("20123456789"));
            Assert.That(credenciales.LiberarCertificado, Is.False);
            Assert.That(otraVez.Certificado, Is.SameAs(credenciales.Certificado), "Se guarda en memoria.");
        }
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

        using (Assert.EnterMultipleScope())
        {
            Assert.That(sinConfigurar, Is.Null);
            Assert.That(configuradas.UsuarioSol, Is.EqualTo("FACTURA1"));
            Assert.That(configuradas.ClaveSol, Is.EqualTo("ClaveSol123"));
            Assert.That(configuradas.Certificado.Thumbprint, Is.EqualTo(certificado.Thumbprint));
            Assert.That(configuradas.Certificado.HasPrivateKey, Is.True);
            Assert.That(configuradas.LiberarCertificado, Is.True);
        }
    }

    /// <summary>El reemplazo de secretos se refleja en la siguiente lectura sin esperar una caché local.</summary>
    [Test]
    public async Task Rotacion_de_credenciales_se_lee_desde_el_almacen()
    {
        using var primero = CertificadoPrueba.Crear("20123456789", "EMPRESA S.A.C.");
        using var segundo = CertificadoPrueba.Crear("20123456789", "EMPRESA S.A.C.");
        var secretos = new Dictionary<string, string> { ["sol"] = "clave-anterior", ["cert"] = Convert.ToBase64String(primero.Export(X509ContentType.Pkcs12, "prueba")), ["cert-clave"] = "prueba" };
        var (proveedor, db) = Proveedor(secretos);
        using var _ = db;
        var empresa = new Empresa { Id = 1, Ruc = "20123456789", RazonSocial = "EMPRESA S.A.C.", Ambiente = AmbienteSunat.Produccion, Credencial = new EmpresaCredencial { EmpresaId = 1, UsuarioSol = "FACTURA1", SecretoClaveSol = "sol", SecretoCertificado = "cert" } };
        var anterior = await proveedor.ObtenerAsync(empresa);
        secretos["sol"] = "clave-nueva";
        secretos["cert"] = Convert.ToBase64String(segundo.Export(X509ContentType.Pkcs12, "prueba"));
        var actual = await proveedor.ObtenerAsync(empresa);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(anterior.ClaveSol, Is.EqualTo("clave-anterior"));
            Assert.That(actual.ClaveSol, Is.EqualTo("clave-nueva"));
            Assert.That(actual.Certificado.Thumbprint, Is.EqualTo(segundo.Thumbprint));
        }
        Assert.That(actual.Certificado.Thumbprint, Is.Not.EqualTo(anterior.Certificado.Thumbprint));
    }

    /// <summary>Una escritura interrumpida no reemplaza las referencias activas de la empresa.</summary>
    [Test]
    public async Task Reemplazo_incompleto_no_mezcla_las_credenciales_activas()
    {
        var empresaActual = new EmpresaActual();
        empresaActual.Establecer(1);
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options, empresaActual);
        var cuenta = new Cuenta { Id = 1, Nombre = "Cuenta", CorreoContacto = "prueba@example.invalid", Activo = true };
        db.Empresas.Add(new Empresa { Id = 1, Cuenta = cuenta, Ruc = "20123456789", RazonSocial = "Empresa", Direccion = "Dirección", Departamento = "Lima", Provincia = "Lima", Distrito = "Lima", Ubigeo = "150101", Activo = true });
        await db.SaveChangesAsync();
        var valores = new Dictionary<string, string>();
        var almacen = new AlmacenFalso(valores);
        var servicio = new CredencialesEmpresaService(new CredencialesEmpresaRepository(db), almacen, new RegistroAuditoriaRepository(db, new ClienteSinSolicitud(), TimeProvider.System), TimeProvider.System);
        using var certificado = CertificadoPrueba.Crear("20123456789", "EMPRESA S.A.C.");
        var pfx = Convert.ToBase64String(certificado.Export(X509ContentType.Pkcs12, "prueba"));
        var primera = await servicio.GuardarAsync(1, new DatosCredencialEmpresa("SOL1", "clave-anterior", pfx, "prueba"));
        Assert.That(primera.Status, Is.True);
        var referenciaAnterior = (await db.EmpresasCredenciales.SingleAsync()).SecretoClaveSol;
        almacen.FallarAlGuardarCertificado = true;

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await servicio.GuardarAsync(1, new DatosCredencialEmpresa("SOL2", "clave-nueva", pfx, "prueba")));
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await db.EmpresasCredenciales.SingleAsync()).SecretoClaveSol, Is.EqualTo(referenciaAnterior));
            Assert.That((await db.EmpresasCredenciales.SingleAsync()).UsuarioSol, Is.EqualTo("SOL1"));
            Assert.That(valores[referenciaAnterior], Is.EqualTo("clave-anterior"));
        }
    }

    /// <summary>No se guardan certificados vencidos o cuya vigencia todavía no comenzó.</summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task Certificado_fuera_de_vigencia_no_modifica_secretos(bool futuro)
    {
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options, new EmpresaActual());
        var valores = new Dictionary<string, string>();
        var servicio = new CredencialesEmpresaService(new CredencialesEmpresaRepository(db), new AlmacenFalso(valores), new RegistroAuditoriaRepository(db, new ClienteSinSolicitud(), TimeProvider.System), TimeProvider.System);
        using var clave = RSA.Create(2048);
        var solicitud = new CertificateRequest("CN=Prueba", clave, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var inicio = futuro ? DateTimeOffset.UtcNow.AddDays(1) : DateTimeOffset.UtcNow.AddDays(-10);
        var fin = futuro ? inicio.AddDays(10) : DateTimeOffset.UtcNow.AddDays(-1);
        using var certificado = solicitud.CreateSelfSigned(inicio, fin);
        var pfx = Convert.ToBase64String(certificado.Export(X509ContentType.Pkcs12, "prueba"));

        var resultado = await servicio.GuardarAsync(1, new DatosCredencialEmpresa("SOL", "clave-ficticia", pfx, "prueba"));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Status, Is.False);
            Assert.That(valores, Is.Empty);
        }
    }

    /// <summary>Un certificado vencido en el almacén no se entrega para firmar.</summary>
    [Test]
    public async Task Certificado_vencido_en_almacen_no_se_utiliza()
    {
        using var clave = RSA.Create(2048);
        var solicitud = new CertificateRequest("CN=Prueba", clave, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var certificado = solicitud.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-10), DateTimeOffset.UtcNow.AddDays(-1));
        var secretos = new Dictionary<string, string> { ["sol"] = "clave-ficticia", ["cert"] = Convert.ToBase64String(certificado.Export(X509ContentType.Pkcs12, "prueba")), ["cert-clave"] = "prueba" };
        var (proveedor, db) = Proveedor(secretos);
        using var _ = db;
        var empresa = new Empresa { Id = 1, Ambiente = AmbienteSunat.Produccion, Credencial = new EmpresaCredencial { EmpresaId = 1, UsuarioSol = "SOL", SecretoClaveSol = "sol", SecretoCertificado = "cert" } };

        Assert.That(await proveedor.ObtenerAsync(empresa), Is.Null);
    }
}