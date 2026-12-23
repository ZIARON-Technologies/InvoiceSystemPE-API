using InvoiceSystemPE.Application.Integraciones;
using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;
using InvoiceSystemPE.Infrastructure.Seguridad;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.IntegrationTests.Infraestructura;

[TestFixture]
public class SuscripcionesRepositoryTests
{
    /// <summary>Una creación concurrente nunca deja claves activas tras desactivar la empresa.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Creacion_de_clave_y_desactivacion_se_coordinan_en_sql()
    {
        var nombre = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var cadena = $"Server=(localdb)\\MSSQLLocalDB;Database={nombre};Integrated Security=true;TrustServerCertificate=true";
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(cadena).Options;
        await using var db = new AppDbContext(opciones, new EmpresaActual());
        try
        {
            await db.Database.MigrateAsync();
            var cuenta = new Cuenta { Nombre = "Cuenta", CorreoContacto = "cuenta@example.invalid", Activo = true };
            var propietario = Usuario(100, "propietario@example.invalid");
            propietario.Id = 0;
            var empresa = Empresa(10, 0, "20131312955");
            empresa.Id = 0;
            empresa.Cuenta = cuenta;
            var plan = await db.Planes.SingleAsync(x => x.Codigo == "PRO");
            db.AddRange(empresa, new CuentaUsuario { Cuenta = cuenta, Usuario = propietario, EsPropietario = true }, new Suscripcion { Cuenta = cuenta, Plan = plan, Estado = EstadoSuscripcion.Activa, FechaInicio = DateTime.UtcNow.AddDays(-1), FechaFin = DateTime.UtcNow.AddDays(1) });
            await db.SaveChangesAsync();
            await using var primero = new AppDbContext(opciones, new EmpresaActual());
            await using var segundo = new AppDbContext(opciones, new EmpresaActual());
            var seguridad = new SeguridadRepository(primero);
            var servicio = new ApiKeysService(new ApiKeysRepository(primero), seguridad, new SuscripcionesService(new SuscripcionesRepository(primero), seguridad, TimeProvider.System), new HasherClave(), TimeProvider.System, new EmpresasRepository(primero), new UsuariosRepository(primero), new ClienteSinSolicitud());
            var crear = servicio.CrearAsync(empresa.Id, propietario.IdPublico, new SolicitudApiKey("Integración", AmbienteApiKey.Prueba, null, true, false));
            var desactivar = new EmpresasRepository(segundo).DesactivarConAuditoriaAsync(empresa.Id, propietario.IdPublico, DateTime.UtcNow);
            await Task.WhenAll((Task)crear, desactivar).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(await desactivar, Is.True);
                Assert.That(await db.ApiKeys.AsNoTracking().AnyAsync(x => x.EmpresaId == empresa.Id && !x.Revocada), Is.False);
                Assert.That((await db.Empresas.AsNoTracking().SingleAsync(x => x.Id == empresa.Id)).Activo, Is.False);
            }
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
    /// <summary>La desactivación conserva datos, revoca solo claves propias y registra al propietario.</summary>
    [Test]
    public async Task Desactivar_empresa_revoca_sus_integraciones_y_se_audita()
    {
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString(), x => x.EnableNullChecks(false)).Options;
        await using var contexto = new AppDbContext(opciones, new EmpresaActual());
        var cuenta = new Cuenta { Id = 1, Activo = true };
        var propietario = Usuario(100, "propietario@ejemplo.pe");
        var otraPersona = Usuario(101, "otro@ejemplo.pe");
        var empresa = Empresa(10, cuenta.Id, "20111111111");
        var otraEmpresa = Empresa(11, cuenta.Id, "20222222222");
        var clave = new ApiKey { CuentaId = cuenta.Id, EmpresaId = empresa.Id, Prefijo = "propia", HashClave = "hash" };
        var otraClave = new ApiKey { CuentaId = cuenta.Id, EmpresaId = otraEmpresa.Id, Prefijo = "otra", HashClave = "hash" };
        contexto.AddRange(cuenta, propietario, otraPersona, empresa, otraEmpresa, clave, otraClave, new CuentaUsuario { Cuenta = cuenta, Usuario = propietario, EsPropietario = true });
        await contexto.SaveChangesAsync();
        var repo = new EmpresasRepository(contexto);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await repo.DesactivarConAuditoriaAsync(empresa.Id, otraPersona.IdPublico, DateTime.UtcNow), Is.False);
            Assert.That(await repo.DesactivarConAuditoriaAsync(empresa.Id, propietario.IdPublico, DateTime.UtcNow), Is.True);
        }
        using (Assert.EnterMultipleScope())
        {
            Assert.That(empresa.Activo, Is.False);
            Assert.That(clave.Revocada, Is.True);
            Assert.That(otraClave.Revocada, Is.False);
            Assert.That(await contexto.Auditorias.CountAsync(x => x.Accion == "empresa.desactivar" && x.UsuarioId == propietario.Id), Is.EqualTo(1));
        }
    }
    /// <summary>El consumo usa la fecha de registro y un intervalo cerrado-abierto, no la fecha fiscal retroactiva.</summary>
    [Test]
    public async Task Consumo_usa_registro_y_respeta_limites_del_periodo()
    {
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString(), x => x.EnableNullChecks(false)).Options;
        await using var contexto = new AppDbContext(opciones, new EmpresaActual());
        contexto.Empresas.Add(Empresa(10, 1, "20111111111"));
        var guia = new GuiaRemision { EmpresaId = 10, FechaEmision = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Unspecified) };
        contexto.GuiasRemision.Add(guia);
        await contexto.SaveChangesAsync();
        var repositorio = new SuscripcionesRepository(contexto);

        var (_, _, comprobantesMes) = await repositorio.ConsumosAsync(1, guia.CreadoEl, guia.CreadoEl.AddTicks(1));
        var (_, _, excluidoComprobantesMes) = await repositorio.ConsumosAsync(1, guia.CreadoEl.AddTicks(-1), guia.CreadoEl);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(comprobantesMes, Is.EqualTo(1));
            Assert.That(excluidoComprobantesMes, Is.Zero);
        }
    }

    [Test]
    public async Task Consumos_cuenta_una_persona_solo_una_vez_y_excluye_bajas_logicas()
    {
        var contexto = CrearContexto();
        var cuenta = new Cuenta { Id = 1, Nombre = "Cuenta", CorreoContacto = "cuenta@ejemplo.pe" };
        var primeraEmpresa = Empresa(10, cuenta.Id, "20111111111");
        var segundaEmpresa = Empresa(11, cuenta.Id, "20222222222");
        var propietaria = Usuario(100, "propietaria@ejemplo.pe");
        var invitada = Usuario(101, "invitada@ejemplo.pe");
        var retirada = Usuario(102, "retirada@ejemplo.pe");

        contexto.AddRange(cuenta, primeraEmpresa, segundaEmpresa, propietaria, invitada, retirada);
        contexto.CuentasUsuarios.Add(new CuentaUsuario { CuentaId = cuenta.Id, UsuarioId = propietaria.Id, EsPropietario = true });
        contexto.EmpresasUsuarios.AddRange(
            new EmpresaUsuario { EmpresaId = primeraEmpresa.Id, UsuarioId = propietaria.Id },
            new EmpresaUsuario { EmpresaId = primeraEmpresa.Id, UsuarioId = invitada.Id },
            new EmpresaUsuario { EmpresaId = segundaEmpresa.Id, UsuarioId = invitada.Id },
            new EmpresaUsuario { EmpresaId = primeraEmpresa.Id, UsuarioId = retirada.Id, BajaEl = DateTime.UtcNow });
        await contexto.SaveChangesAsync();

        var repositorio = new SuscripcionesRepository(contexto);
        var (_, usuarios, _) = await repositorio.ConsumosAsync(cuenta.Id, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(usuarios, Is.EqualTo(2));
            Assert.That(await repositorio.UsuarioUsaCupoAsync(cuenta.Id, invitada.Id), Is.True);
            Assert.That(await repositorio.UsuarioUsaCupoAsync(cuenta.Id, retirada.Id), Is.False);
        }
    }

    /// <summary>Una empresa inactiva libera cupos sin borrar el consumo de documentos ya registrados.</summary>
    [Test]
    public async Task Empresa_inactiva_no_consume_cupos_pero_conserva_el_consumo_historico()
    {
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString(), x => x.EnableNullChecks(false)).Options;
        await using var contexto = new AppDbContext(opciones, new EmpresaActual());
        var activa = Empresa(10, 1, "20111111111");
        var inactiva = Empresa(11, 1, "20222222222");
        inactiva.Activo = false;
        var invitada = Usuario(101, "invitada@ejemplo.pe");
        var guia = new GuiaRemision { EmpresaId = inactiva.Id };
        contexto.AddRange(activa, inactiva, invitada, guia, new EmpresaUsuario { EmpresaId = inactiva.Id, UsuarioId = invitada.Id });
        await contexto.SaveChangesAsync();
        var repositorio = new SuscripcionesRepository(contexto);
        var (empresas, usuarios, comprobantes) = await repositorio.ConsumosAsync(1, guia.CreadoEl, guia.CreadoEl.AddTicks(1));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(empresas, Is.EqualTo(1));
            Assert.That(usuarios, Is.Zero);
            Assert.That(comprobantes, Is.EqualTo(1));
            Assert.That(await repositorio.UsuarioUsaCupoAsync(1, invitada.Id), Is.False);
        }
    }

    private static AppDbContext CrearContexto()
    {
        var opciones = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new AppDbContext(opciones, new EmpresaActual());
    }

    private static Empresa Empresa(int id, int cuentaId, string ruc)
    {
        return new Empresa
        {
            Id = id,
            CuentaId = cuentaId,
            Ruc = ruc,
            RazonSocial = "Empresa de prueba",
            Direccion = "Dirección de prueba",
            Departamento = "Lima",
            Provincia = "Lima",
            Distrito = "Lima",
            Ubigeo = "150101"
        };
    }

    private static Usuario Usuario(int id, string correo)
    {
        return new Usuario { Id = id, Correo = correo, Nombres = "Nombre", ApellidoPaterno = "Paterno", ApellidoMaterno = "Materno", PasswordHash = "hash" };
    }
}