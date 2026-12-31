using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;
using InvoiceSystemPE.Infrastructure.Seguridad;

using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.IntegrationTests.Infraestructura;

/// <summary>Verifica el registro de tarjetas con proveedor simulado.</summary>
[TestFixture]
public sealed class TarjetasPagoServiceTests
{
    /// <summary>Un reintento idempotente no llama de nuevo al proveedor ni expone sus referencias.</summary>
    [TestCase(false, false)]
    [TestCase(false, true)]
    [TestCase(true, false)]
    public async Task Registro_no_reenvia_token_aun_si_el_resultado_es_incierto(bool fallar, bool fallarEliminacion)
    {
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString(), x => x.EnableNullChecks(false)).Options;
        var empresaActual = new EmpresaActual();
        empresaActual.Establecer(10);
        await using var contexto = new AppDbContext(opciones, empresaActual);
        var usuario = new Usuario { Id = 1, IdPublico = Guid.NewGuid() };
        var cuenta = new Cuenta { Id = 1 };
        contexto.AddRange(usuario, cuenta, new Empresa { Id = 10, CuentaId = 1 }, new CuentaUsuario { CuentaId = 1, UsuarioId = 1, EsPropietario = true });
        await contexto.SaveChangesAsync();
        var proveedor = new PasarelaSimulada { FallarTarjeta = fallar, FallarEliminacion = fallarEliminacion };
        var configuracion = new OpcionesTarjetasPago { VersionCondiciones = "v1", UrlCondiciones = "https://ejemplo.invalid/condiciones", TextoCondiciones = "Condiciones de prueba" };
        var servicio = new TarjetasPagoService(new EmpresasRepository(contexto), new SeguridadRepository(contexto), new TarjetasPagoRepository(contexto), proveedor, new ProtectorReferenciasTarjeta(new EphemeralDataProtectionProvider()), configuracion, TimeProvider.System);
        var solicitud = new SolicitudTarjetaPago(Guid.NewGuid(), true, "v1", "tkn_test_ficticio", new DatosClientePasarela("Nombre", "Apellido", "correo@ejemplo.pe", "Dirección", "Lima", "PE", "999999999"), configuracion.HuellaCondiciones());

        using (Assert.EnterMultipleScope())
        {
            Assert.That((await servicio.CondicionesAsync(10, usuario.IdPublico)).Value.Version, Is.EqualTo("v1"));
            Assert.That((await servicio.CondicionesAsync(10, Guid.NewGuid())).Status, Is.False);
        }
        configuracion.UrlCondiciones = "http://ejemplo.invalid/condiciones";
        Assert.That((await servicio.RegistrarAsync(10, usuario.IdPublico, solicitud)).Status, Is.False);
        configuracion.UrlCondiciones = "https://ejemplo.invalid/condiciones";
        var sinPermiso = await servicio.RegistrarAsync(10, Guid.NewGuid(), solicitud);
        var condicionesInvalidas = await servicio.RegistrarAsync(10, usuario.IdPublico, solicitud with { VersionCondiciones = "otra" });
        var sinAceptacion = await servicio.RegistrarAsync(10, usuario.IdPublico, solicitud with { AceptaCondiciones = false });
        using (Assert.EnterMultipleScope())
        {
            Assert.That(sinPermiso.Status || condicionesInvalidas.Status || sinAceptacion.Status, Is.False);
            Assert.That(proveedor.Clientes, Is.Zero);
        }

        configuracion.TextoCondiciones = "Condiciones modificadas";
        Assert.That((await servicio.RegistrarAsync(10, usuario.IdPublico, solicitud)).Status, Is.False);
        configuracion.TextoCondiciones = "Condiciones de prueba";
        var primero = await servicio.RegistrarAsync(10, usuario.IdPublico, solicitud);
        var segundo = await servicio.RegistrarAsync(10, usuario.IdPublico, solicitud);
        var registro = await contexto.Set<TarjetaPago>().AsNoTracking().SingleAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(primero.Status && segundo.Status, Is.True);
            Assert.That(primero.Value.Estado, Is.EqualTo(fallar ? EstadoTarjetaPago.ResultadoDesconocido : EstadoTarjetaPago.Activa));
            Assert.That(segundo.Value.Id, Is.EqualTo(primero.Value.Id));
            Assert.That(proveedor.Clientes, Is.EqualTo(1));
            Assert.That(proveedor.Tarjetas, Is.EqualTo(1));
            Assert.That(registro.ClienteProtegido, Does.Not.Contain("cus_test_ficticio"));
            Assert.That(System.Text.Encoding.UTF8.GetString(registro.TextoCondicionesUtf8), Is.EqualTo(configuracion.TextoCondiciones));
            Assert.That(registro.HuellaCondiciones, Is.EqualTo(configuracion.HuellaCondiciones()));
            Assert.That(registro.UrlCondiciones, Is.EqualTo(configuracion.UrlCondiciones));
        }
        var evidencia = await servicio.AceptacionAsync(10, usuario.IdPublico, registro.IdPublico);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(evidencia.Value.Texto, Is.EqualTo(configuracion.TextoCondiciones));
            Assert.That((await servicio.AceptacionAsync(10, Guid.NewGuid(), registro.IdPublico)).Status, Is.False);
        }
        var tarjetaPersistida = await contexto.Set<TarjetaPago>().SingleAsync();
        var textoOriginal = tarjetaPersistida.TextoCondicionesUtf8;
        tarjetaPersistida.TextoCondicionesUtf8 = System.Text.Encoding.UTF8.GetBytes("Texto alterado");
        await contexto.SaveChangesAsync();
        Assert.That((await servicio.AceptacionAsync(10, usuario.IdPublico, registro.IdPublico)).Status, Is.False);
        tarjetaPersistida.TextoCondicionesUtf8 = textoOriginal;
        await contexto.SaveChangesAsync();
        if (!fallar)
        {
            Assert.That(registro.TarjetaProtegida, Does.Not.Contain("crd_test_ficticia"));
            var ajena = await servicio.DeshabilitarAsync(10, Guid.NewGuid(), primero.Value.Id);
            Assert.That(ajena.Status, Is.False);
            var deshabilitada = await servicio.DeshabilitarAsync(10, usuario.IdPublico, primero.Value.Id);
            var repetida = await servicio.DeshabilitarAsync(10, usuario.IdPublico, primero.Value.Id);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(deshabilitada.Value.Estado, Is.EqualTo(EstadoTarjetaPago.Retirada));
                Assert.That(repetida.Value.Estado, Is.EqualTo(EstadoTarjetaPago.Retirada));
                Assert.That((await contexto.Set<TarjetaPago>().AsNoTracking().SingleAsync()).RetiradaEl, Is.Not.Null);
            }
            var borradoAjeno = await servicio.EliminarEnProveedorAsync(10, Guid.NewGuid(), primero.Value.Id);
            Assert.That(borradoAjeno.Status, Is.False);
            var eliminado = await servicio.EliminarEnProveedorAsync(10, usuario.IdPublico, primero.Value.Id);
            var repeticion = await servicio.EliminarEnProveedorAsync(10, usuario.IdPublico, primero.Value.Id);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(eliminado.Status, Is.EqualTo(!fallarEliminacion));
                Assert.That(repeticion.Status, Is.EqualTo(!fallarEliminacion));
                Assert.That(proveedor.Eliminaciones, Is.EqualTo(1));
            }
            var final = await contexto.Set<TarjetaPago>().AsNoTracking().SingleAsync();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(final.EliminacionSolicitadaEl, Is.Not.Null);
                Assert.That(final.EliminacionConfirmadaEl.HasValue, Is.EqualTo(!fallarEliminacion));
                Assert.That(final.TarjetaProtegida is null, Is.EqualTo(!fallarEliminacion));
            }
        }
    }

    /// <summary>La conciliación solo acepta una tarjeta del mismo cliente y guarda una auditoría sin secretos.</summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task Conciliacion_valida_cliente_en_proveedor(bool clienteCoincide)
    {
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString(), x => x.EnableNullChecks(false)).Options;
        await using var contexto = new AppDbContext(opciones, new EmpresaActual());
        var cuenta = new Cuenta { Id = 1 };
        var operador = new Usuario { Id = 2, IdPublico = Guid.NewGuid(), Activo = true, MfaHabilitado = true };
        var tarjeta = new TarjetaPago { Cuenta = cuenta, Estado = EstadoTarjetaPago.ResultadoDesconocido, ClaveIdempotencia = Guid.NewGuid(), VersionCondiciones = "v1" };
        var protector = new ProtectorReferenciasTarjeta(new EphemeralDataProtectionProvider());
        tarjeta.ClienteProtegido = protector.Proteger(1, tarjeta.IdPublico, true, "cus_test_ficticio");
        contexto.AddRange(cuenta, operador, tarjeta);
        await contexto.SaveChangesAsync();
        var auditoria = new AuditoriaSimulada();
        var proveedor = new PasarelaSimulada { ClienteConsultado = clienteCoincide ? "cus_test_ficticio" : "cus_test_ajeno" };
        var servicio = new ConciliacionTarjetasService(new UsuariosRepository(contexto), new TarjetasPagoRepository(contexto), auditoria, proveedor, protector, TimeProvider.System);
        var resultado = await servicio.ConciliarRegistroAsync(operador.IdPublico, tarjeta.IdPublico, new SolicitudConciliacionTarjeta("crd_test_ficticia", "Consulta operativa"));

        Assert.That(resultado.Status, Is.EqualTo(clienteCoincide));
        var guardada = await contexto.Set<TarjetaPago>().AsNoTracking().SingleAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(guardada.Estado, Is.EqualTo(clienteCoincide ? EstadoTarjetaPago.Activa : EstadoTarjetaPago.ResultadoDesconocido));
            Assert.That(auditoria.Registros, Has.Count.EqualTo(1));
            Assert.That(System.Text.Json.JsonSerializer.Serialize(auditoria.Registros), Does.Not.Contain("crd_test_ficticia").And.Not.Contain("cus_test_ficticio"));
            Assert.That(await contexto.Auditorias.CountAsync(x => x.Accion == "plataforma.tarjetas.conciliar-registro"), Is.EqualTo(clienteCoincide ? 1 : 0));
        }
    }

    /// <summary>Una tarjeta inactiva no se considera eliminada y un cliente diferente no se acepta.</summary>
    [TestCase(true, true)]
    [TestCase(false, true)]
    [TestCase(false, false)]
    public async Task Consulta_de_eliminacion_no_confirma_el_borrado(bool activa, bool clienteCoincide)
    {
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString(), x => x.EnableNullChecks(false)).Options;
        await using var contexto = new AppDbContext(opciones, new EmpresaActual());
        var cuenta = new Cuenta { Id = 1 };
        var operador = new Usuario { Id = 2, IdPublico = Guid.NewGuid(), Activo = true, MfaHabilitado = true };
        var tarjeta = new TarjetaPago { Cuenta = cuenta, Estado = EstadoTarjetaPago.Retirada, EliminacionSolicitadaEl = DateTime.UtcNow, ClaveIdempotencia = Guid.NewGuid(), VersionCondiciones = "v1" };
        var protector = new ProtectorReferenciasTarjeta(new EphemeralDataProtectionProvider());
        tarjeta.ClienteProtegido = protector.Proteger(1, tarjeta.IdPublico, true, "cus_test_ficticio");
        tarjeta.TarjetaProtegida = protector.Proteger(1, tarjeta.IdPublico, false, "crd_test_ficticia");
        contexto.AddRange(cuenta, operador, tarjeta);
        await contexto.SaveChangesAsync();
        var auditoria = new AuditoriaSimulada();
        var proveedor = new PasarelaSimulada { ClienteConsultado = clienteCoincide ? "cus_test_ficticio" : "cus_test_ajeno", TarjetaActiva = activa };
        var servicio = new ConciliacionTarjetasService(new UsuariosRepository(contexto), new TarjetasPagoRepository(contexto), auditoria, proveedor, protector, TimeProvider.System);
        var resultado = await servicio.ConsultarEliminacionAsync(operador.IdPublico, tarjeta.IdPublico, "Revisión operativa");

        Assert.That(resultado.Status, Is.EqualTo(clienteCoincide));
        if (clienteCoincide)
        {
            Assert.That(resultado.Value.ActivaEnProveedor, Is.EqualTo(activa));
        }

        var guardada = await contexto.Set<TarjetaPago>().AsNoTracking().SingleAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(guardada.EliminacionConfirmadaEl, Is.Null);
            Assert.That(guardada.TarjetaProtegida, Is.Not.Null);
            Assert.That(auditoria.Registros, Has.Count.EqualTo(1));
            Assert.That(System.Text.Json.JsonSerializer.Serialize(auditoria.Registros), Does.Not.Contain("crd_test_ficticia"));
        }
    }

    private sealed class AuditoriaSimulada : IRegistroAuditoria
    {
        public List<Auditoria> Registros { get; } = [];

        public Task RegistrarAsync(Auditoria auditoria, CancellationToken cancellationToken = default)
        {
            Registros.Add(auditoria);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<Auditoria>> RecientesAsync(int usuarioId, string prefijo, int top, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task<bool> ExisteAsync(int empresaId, string accion, DateTime desde, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }
    }

    private sealed class PasarelaSimulada : IPasarelaTarjetas
    {
        public bool FallarTarjeta { get; set; }
        public bool FallarEliminacion { get; set; }
        public int Clientes { get; private set; }
        public int Tarjetas { get; private set; }
        public int Eliminaciones { get; private set; }
        public string ClienteConsultado { get; set; } = "cus_test_ficticio";
        public bool TarjetaActiva { get; set; } = true;

        public bool Disponible()
        {
            return true;
        }

        public Task<string> CrearClienteAsync(DatosClientePasarela datos, CancellationToken cancellationToken = default)
        {
            Clientes++;
            return Task.FromResult("cus_test_ficticio");
        }

        public Task<TarjetaPasarela> CrearTarjetaAsync(string clienteId, string tokenTemporal, CancellationToken cancellationToken = default)
        {
            Tarjetas++;
            if (FallarTarjeta)
            {
                throw new HttpRequestException();
            }

            return Task.FromResult(new TarjetaPasarela("crd_test_ficticia", clienteId, "Visa", "1234"));
        }

        public Task EliminarTarjetaAsync(string tarjetaId, CancellationToken cancellationToken = default)
        {
            Eliminaciones++;
            if (FallarEliminacion)
            {
                throw new HttpRequestException();
            }

            return Task.CompletedTask;
        }

        public Task<TarjetaPasarela> ConsultarTarjetaAsync(string tarjetaId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new TarjetaPasarela(tarjetaId, ClienteConsultado, "Visa", "1234", TarjetaActiva));
        }
    }
}