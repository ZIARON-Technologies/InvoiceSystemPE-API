using InvoiceSystemPE.Application.Trazabilidad;
using InvoiceSystemPE.Common.Observabilidad;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Interceptors;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;
using InvoiceSystemPE.Infrastructure.Observabilidad;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.IntegrationTests.Infraestructura;

/// <summary>Auditoría, consulta administrativa y eventos técnicos.</summary>
[TestFixture]
public sealed class TrazabilidadTests
{
    private static readonly string[] ErroresConsulta = ["resultado", "tamano"];

    [Test]
    public void Cola_llena_descarta_sin_bloquear_y_deshabilitada_no_registra()
    {
        var cola = new ColaEventosTecnicos(new OpcionesObservabilidad { CapacidadCola = 1 });
        var apagada = new ColaEventosTecnicos(new OpcionesObservabilidad { RegistrarEventos = false });
        using (Assert.EnterMultipleScope())
        {
            Assert.That(cola.Registrar(new EventoTecnico { Origen = "api", Tipo = "x" }), Is.True);
            Assert.That(cola.Registrar(new EventoTecnico { Origen = "api", Tipo = "x" }), Is.False);
            Assert.That(apagada.Registrar(new EventoTecnico { Origen = "api", Tipo = "x" }), Is.False);
        }
    }

    [Test]
    public void Errores_del_navegador_se_depuran_y_la_identidad_no_sale_del_cuerpo()
    {
        var eventos = new EventosEnLista();
        var servicio = new ErroresClienteService(eventos, TimeProvider.System);
        var usuario = Guid.NewGuid();
        var jwt = "eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiIxMjM0NTY3ODkwIn0.firmaFirmaFirma";
        var error = new ErrorCliente("error", $"Falló con {jwt} para ana@example.com y tarjeta 4111 1111 1111 1111\u0007", "/comprobantes?token=abc#token=xyz", "at x (main.js:1)", "1.2.3", "id<script>");

        var resultado = servicio.Recibir(error, usuario, null);

        var evento = eventos.Lista.Single();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Status, Is.True);
            Assert.That(evento.Mensaje, Does.Not.Contain(jwt).And.Not.Contain("ana@example.com").And.Not.Contain("4111"));
            Assert.That(evento.Mensaje.Any(char.IsControl), Is.False);
            Assert.That(evento.Ruta, Is.EqualTo("/comprobantes"));
            Assert.That(evento.Correlacion, Is.Null);
            Assert.That(evento.UsuarioIdPublico, Is.EqualTo(usuario));
            Assert.That(evento.Origen, Is.EqualTo(EventosTecnicos.OrigenNavegador));
            Assert.That(servicio.Recibir(error with { Tipo = "otro" }, null, null).Status, Is.False);
            Assert.That(servicio.Recibir(error with { Mensaje = " " }, null, null).Status, Is.False);
            Assert.That(ErroresClienteService.Depurar(new string('a', 900), 500), Has.Length.LessThanOrEqualTo(500));
        }
    }

    [Test]
    public async Task Interceptor_completa_resultado_seguimiento_e_ip_de_la_auditoria()
    {
        var cliente = new ClienteFijo { Ip = "10.0.0.1", Correlacion = "seguimiento-1" };
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString())
            .AddInterceptors(new CompletarAuditoriaInterceptor(cliente)).Options;
        await using var db = new AppDbContext(opciones, new EmpresaActual());
        db.Auditorias.Add(new Auditoria { Accion = "prueba", Fecha = DateTime.UtcNow });
        await db.SaveChangesAsync();

        var guardada = await db.Auditorias.SingleAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(guardada.Resultado, Is.EqualTo(ResultadosAuditoria.Exito));
            Assert.That(guardada.Correlacion, Is.EqualTo("seguimiento-1"));
            Assert.That(guardada.Ip, Is.EqualTo("10.0.0.1"));
        }
    }

    [Test]
    public async Task Consulta_de_empresa_solo_ve_su_empresa_oculta_ip_y_queda_auditada()
    {
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString(), x => x.EnableNullChecks(false)).Options;
        await using var db = new AppDbContext(opciones, new EmpresaActual());
        var ahora = DateTime.UtcNow;
        var cuenta = new Cuenta { Id = 1, Activo = true };
        var empresaA = new Empresa { Id = 10, Cuenta = cuenta, Ruc = "20100000001" };
        var empresaB = new Empresa { Id = 11, Cuenta = cuenta, Ruc = "20100000002" };
        db.AddRange(cuenta, empresaA, empresaB,
            new Auditoria { Accion = "comprobante.emitido", EmpresaId = 10, Fecha = ahora.AddHours(-1), Ip = "10.0.0.1", Resultado = ResultadosAuditoria.Exito },
            new Auditoria { Accion = "comprobante.emitido", EmpresaId = 11, Fecha = ahora.AddHours(-1), Ip = "10.0.0.2", Resultado = ResultadosAuditoria.Exito },
            new Auditoria { Accion = "acceso.denegado", EmpresaId = 10, Fecha = ahora.AddDays(-30), Resultado = ResultadosAuditoria.Denegado });
        await db.SaveChangesAsync();
        var auditoria = new RegistroAuditoriaRepository(db, new ClienteFijo(), TimeProvider.System);
        var servicio = new ConsultaAuditoriaService(new ConsultaAuditoriaRepository(db), auditoria, TimeProvider.System);

        var pagina = await servicio.ListarEmpresaAsync(10, new ConsultaAuditoria(cuenta.IdPublico, empresaB.IdPublico, null, "comprobante.", null, null, null, null, 1, 10));
        var rangoLargo = await servicio.ListarEmpresaAsync(10, new ConsultaAuditoria(null, null, null, null, null, ahora.AddDays(-200), ahora, null, 1, 10));
        var tamanoInvalido = await servicio.ListarPlataformaAsync(new ConsultaAuditoria(null, null, null, null, "otro", null, null, null, 1, 500));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(pagina.Status, Is.True);
            Assert.That(pagina.Value.Items, Has.Count.EqualTo(1));
            Assert.That(pagina.Value.Items[0].EmpresaRuc, Is.EqualTo("20100000001"));
            Assert.That(pagina.Value.Items[0].Ip, Is.Null);
            Assert.That(pagina.Value.HaySiguiente, Is.False);
            Assert.That(rangoLargo.Status, Is.False);
            Assert.That(tamanoInvalido.FieldErrors.Keys, Is.SupersetOf(ErroresConsulta));
            Assert.That(await db.Auditorias.CountAsync(x => x.Accion == AccionesAuditoria.AuditoriaEmpresaConsultada && x.EmpresaId == 10), Is.EqualTo(1));
        }
    }

    [Test]
    public async Task Consulta_de_plataforma_filtra_por_empresa_y_pagina_sin_contar()
    {
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString(), x => x.EnableNullChecks(false)).Options;
        await using var db = new AppDbContext(opciones, new EmpresaActual());
        var ahora = DateTime.UtcNow;
        var cuenta = new Cuenta { Id = 1, Activo = true };
        var empresa = new Empresa { Id = 10, Cuenta = cuenta, Ruc = "20100000001" };
        db.AddRange(cuenta, empresa);
        for (var i = 0; i < 3; i++)
        {
            db.Add(new Auditoria { Accion = "serie.creada", EmpresaId = 10, Fecha = ahora.AddMinutes(-i), Resultado = ResultadosAuditoria.Exito });
        }

        db.Add(new EventoTecnico { Fecha = ahora, Origen = EventosTecnicos.OrigenWorker, Tipo = EventosTecnicos.TrabajoFallido, Ruta = "sunat" });
        await db.SaveChangesAsync();
        var servicio = new ConsultaAuditoriaService(new ConsultaAuditoriaRepository(db), new RegistroAuditoriaRepository(db, new ClienteFijo(), TimeProvider.System), TimeProvider.System);

        var primera = await servicio.ListarPlataformaAsync(new ConsultaAuditoria(null, empresa.IdPublico, null, "serie.", null, null, null, null, 1, 2));
        var inexistente = await servicio.ListarPlataformaAsync(new ConsultaAuditoria(null, Guid.NewGuid(), null, null, null, null, null, null, 1, 10));
        var eventos = await servicio.ListarEventosAsync(new ConsultaEventosTecnicos(EventosTecnicos.OrigenWorker, null, null, null, null, 1, 10));
        var origenInvalido = await servicio.ListarEventosAsync(new ConsultaEventosTecnicos("otro", null, null, null, null, 1, 10));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(primera.Value.Items, Has.Count.EqualTo(2));
            Assert.That(primera.Value.HaySiguiente, Is.True);
            Assert.That(inexistente.Value.Items, Is.Empty);
            Assert.That(eventos.Value.Items.Single().Ruta, Is.EqualTo("sunat"));
            Assert.That(origenInvalido.Status, Is.False);
            Assert.That(await db.Auditorias.CountAsync(x => x.Accion == AccionesAuditoria.AuditoriaConsultada), Is.EqualTo(2));
            Assert.That(await db.Auditorias.CountAsync(x => x.Accion == AccionesAuditoria.EventosTecnicosConsultados), Is.EqualTo(1));
        }
    }

    private sealed class EventosEnLista : IRegistroEventosTecnicos
    {
        public List<EventoTecnico> Lista { get; } = [];

        public bool Registrar(EventoTecnico evento)
        {
            Lista.Add(evento);
            return true;
        }
    }

    private sealed class ClienteFijo : IClienteActual
    {
        public string Ip { get; init; }

        public string Navegador => null;

        public string Correlacion { get; init; }

        public Guid? UsuarioIdPublico => null;
    }
}