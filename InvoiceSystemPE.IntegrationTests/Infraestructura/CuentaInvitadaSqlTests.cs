using InvoiceSystemPE.Application.Autenticacion;
using InvoiceSystemPE.Application.Empresas;
using InvoiceSystemPE.Application.MiPerfil;
using InvoiceSystemPE.Application.Seguridad;
using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace InvoiceSystemPE.IntegrationTests.Infraestructura;

/// <summary>Verifica la creación de cuenta propia para usuarios invitados.</summary>
[TestFixture]
public sealed class CuentaInvitadaSqlTests
{
    /// <summary>Dos solicitudes simultáneas crean una sola cuenta de prueba y una empresa por RUC.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Primera_cuenta_invitada_se_crea_una_vez_en_sql()
    {
        var nombre = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var cadena = $"Server=(localdb)\\MSSQLLocalDB;Database={nombre};Integrated Security=true;TrustServerCertificate=true";
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(cadena).Options;
        await using var db = new AppDbContext(opciones, new EmpresaActual());
        try
        {
            await db.Database.MigrateAsync();
            if (!await db.Ubigeos.AnyAsync(x => x.Codigo == "150122"))
            {
                db.Ubigeos.Add(new Ubigeo { Codigo = "150122", Departamento = "LIMA", Provincia = "LIMA", Distrito = "MIRAFLORES" });
            }

            var usuario = new Usuario { Correo = "invitado@example.invalid", Nombres = "Persona", ApellidoPaterno = "Invitada", ApellidoMaterno = "Prueba", PasswordHash = "hash-ficticio", Activo = true };
            db.Usuarios.Add(usuario);
            await db.SaveChangesAsync();
            using var fabrica = new WebApplicationFactory<WebAPI.Program>().WithWebHostBuilder(builder =>
            {
                builder.UseSetting("Database:CargarCatalogosAlIniciar", "false");
                builder.ConfigureServices(services =>
                {
                    services.RemoveAll<DbContextOptions<AppDbContext>>();
                    services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                    services.AddDbContext<AppDbContext>(o => o.UseSqlServer(cadena));
                });
            });
            using var primero = fabrica.Services.CreateScope();
            using var segundo = fabrica.Services.CreateScope();
            var datos = new DatosEmpresa("20131312955", "Empresa propia", null, "Av. Prueba 123", null, "150122", null, null);

            var resultados = await Task.WhenAll(primero.ServiceProvider.GetRequiredService<IEmpresasService>().RegistrarAsync(usuario.IdPublico, datos), segundo.ServiceProvider.GetRequiredService<IEmpresasService>().RegistrarAsync(usuario.IdPublico, datos)).WaitAsync(TimeSpan.FromSeconds(30));

            Assert.That(resultados.Count(x => x.Status), Is.EqualTo(1));
            var cuentas = await db.Cuentas.AsNoTracking().Where(x => x.Usuarios.Any(u => u.UsuarioId == usuario.Id && u.EsPropietario)).ToListAsync();
            Assert.That(cuentas, Has.Count.EqualTo(1));
            var prueba = await db.Suscripciones.AsNoTracking().SingleAsync(x => x.CuentaId == cuentas[0].Id);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(prueba.Estado, Is.EqualTo(EstadoSuscripcion.Prueba));
                Assert.That(prueba.LimitePruebaComprobantes, Is.GreaterThan(0));
                Assert.That(await db.Empresas.IgnoreQueryFilters().CountAsync(x => x.CuentaId == cuentas[0].Id), Is.EqualTo(1));
            }

            var empresaCreada = await db.Empresas.IgnoreQueryFilters().SingleAsync(x => x.CuentaId == cuentas[0].Id);
            using (var propiedad = fabrica.Services.CreateScope())
            {
                propiedad.ServiceProvider.GetRequiredService<IControlEmpresaActual>().Establecer(empresaCreada.Id);
                var repositorio = propiedad.ServiceProvider.GetRequiredService<IRepositorioEmpresas>();
                Assert.That(await repositorio.EsPropietarioAsync(empresaCreada.Id, usuario.IdPublico), Is.True);
                await db.Usuarios.Where(x => x.Id == usuario.Id).ExecuteUpdateAsync(x => x.SetProperty(u => u.Activo, false));
                Assert.That(await repositorio.EsPropietarioAsync(empresaCreada.Id, usuario.IdPublico), Is.False);
                await db.Usuarios.Where(x => x.Id == usuario.Id).ExecuteUpdateAsync(x => x.SetProperty(u => u.Activo, true));
                await db.Empresas.IgnoreQueryFilters().Where(x => x.Id == empresaCreada.Id).ExecuteUpdateAsync(x => x.SetProperty(e => e.Activo, false));
                Assert.That(await repositorio.EsPropietarioAsync(empresaCreada.Id, usuario.IdPublico), Is.False);
                await db.Empresas.IgnoreQueryFilters().Where(x => x.Id == empresaCreada.Id).ExecuteUpdateAsync(x => x.SetProperty(e => e.Activo, true));
                await db.Cuentas.Where(x => x.Id == cuentas[0].Id).ExecuteUpdateAsync(x => x.SetProperty(c => c.Activo, false));
                Assert.That(await repositorio.EsPropietarioAsync(empresaCreada.Id, usuario.IdPublico), Is.False);
                await db.Cuentas.Where(x => x.Id == cuentas[0].Id).ExecuteUpdateAsync(x => x.SetProperty(c => c.Activo, true));
            }

            await db.Suscripciones.Where(x => x.Id == prueba.Id).ExecuteUpdateAsync(x => x.SetProperty(s => s.LimitePruebaComprobantes, 1));
            var empresaActualPrimera = new EmpresaActual();
            var empresaActualSegunda = new EmpresaActual();
            empresaActualPrimera.Establecer(empresaCreada.Id);
            empresaActualSegunda.Establecer(empresaCreada.Id);
            await using (var primerContexto = new AppDbContext(opciones, empresaActualPrimera))
            await using (var segundoContexto = new AppDbContext(opciones, empresaActualSegunda))
            {
                var primerRepo = new ComprobantesRepository(primerContexto);
                var segundoRepo = new ComprobantesRepository(segundoContexto);
                await using var primeraTransaccion = await primerRepo.IniciarTransaccionAsync();
                await primerRepo.BloquearCuentaAsync(cuentas[0].Id);
                primerContexto.GuiasRemision.Add(new GuiaRemision { EmpresaId = empresaCreada.Id, Tipo = TipoGuiaRemision.Remitente, Serie = "T001", Numero = 1, FechaEmision = DateTime.UtcNow, FechaInicioTraslado = DateTime.UtcNow, MotivoTraslado = "01", ModalidadTransporte = "02", DestinatarioTipoDocumento = "6", DestinatarioNumeroDocumento = "20131312955", DestinatarioNombre = "Destinatario", DireccionPartida = "Partida", UbigeoPartida = "150122", DireccionLlegada = "Llegada", UbigeoLlegada = "150122", UnidadPeso = "KGM" });
                await primerContexto.SaveChangesAsync();
                async Task<bool> ConsultarCupoAsync()
                {
                    await using var transaccion = await segundoRepo.IniciarTransaccionAsync();
                    await segundoRepo.BloquearCuentaAsync(cuentas[0].Id);
                    var servicio = new SuscripcionesService(new SuscripcionesRepository(segundoContexto), new SeguridadRepository(segundoContexto), TimeProvider.System);
                    var permitido = await servicio.PuedeEmitirAsync(empresaCreada.Id);
                    await transaccion.ConfirmarAsync();

                    return permitido.Status;
                }

                var consulta = ConsultarCupoAsync();
                await Task.Delay(150);
                Assert.That(consulta.IsCompleted, Is.False);
                await primeraTransaccion.ConfirmarAsync();
                Assert.That(await consulta.WaitAsync(TimeSpan.FromSeconds(20)), Is.False);
            }

            await db.GuiasRemision.IgnoreQueryFilters().Where(x => x.EmpresaId == empresaCreada.Id).ExecuteDeleteAsync();
            await db.Suscripciones.Where(x => x.Id == prueba.Id).ExecuteUpdateAsync(x => x.SetProperty(s => s.LimitePruebaComprobantes, prueba.LimitePruebaComprobantes));
            using (var planScope = fabrica.Services.CreateScope())
            {
                planScope.ServiceProvider.GetRequiredService<IControlEmpresaActual>().Establecer(empresaCreada.Id);
                var servicioPlan = planScope.ServiceProvider.GetRequiredService<ISuscripcionesService>();
                Assert.That((await servicioPlan.PuedeEmitirAsync(empresaCreada.Id)).Status, Is.True);
                await db.Suscripciones.Where(x => x.Id == prueba.Id).ExecuteUpdateAsync(x => x.SetProperty(s => s.Estado, EstadoSuscripcion.Suspendida));
                Assert.That((await servicioPlan.PuedeEmitirAsync(empresaCreada.Id)).Status, Is.False);
                await db.Suscripciones.Where(x => x.Id == prueba.Id).ExecuteUpdateAsync(x => x.SetProperty(s => s.Estado, EstadoSuscripcion.Prueba));
                Assert.That((await servicioPlan.PuedeEmitirAsync(empresaCreada.Id)).Status, Is.True);
            }

            var perfil = await db.Perfiles.AsNoTracking().FirstAsync(x => x.CuentaId == cuentas[0].Id && x.EsAdministrador);
            var datosPerfil = new DatosPerfilAcceso("Perfil de prueba", "Perfil temporal", [InvoiceSystemPE.Common.Seguridad.Permisos.SeguridadAdministrar]);
            using (var perfiles = fabrica.Services.CreateScope())
            {
                perfiles.ServiceProvider.GetRequiredService<IControlEmpresaActual>().Establecer(empresaCreada.Id);
                var servicio = perfiles.ServiceProvider.GetRequiredService<ISeguridadService>();
                var creado = await servicio.CrearPerfilAsync(empresaCreada.Id, usuario.IdPublico, datosPerfil);
                Assert.That(creado.Status, Is.True, creado.Message);
                await using var bloqueo = new AppDbContext(opciones, new EmpresaActual());
                await using var transaccion = await bloqueo.Database.BeginTransactionAsync();
                await bloqueo.Cuentas.FromSql($"SELECT * FROM [Cuenta] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {cuentas[0].Id}").SingleAsync();
                var cambio = servicio.ActualizarPerfilAsync(empresaCreada.Id, usuario.IdPublico, creado.Value.IdPublico, datosPerfil with { Nombre = "Perfil cambiado" });
                await Task.Delay(150);
                Assert.That(cambio.IsCompleted, Is.False);
                await bloqueo.EmpresasUsuarios.IgnoreQueryFilters().Where(x => x.EmpresaId == empresaCreada.Id && x.UsuarioId == usuario.Id).ExecuteUpdateAsync(x => x.SetProperty(a => a.Activo, false));
                await transaccion.CommitAsync();
                using (Assert.EnterMultipleScope())
                {
                    Assert.That((await cambio.WaitAsync(TimeSpan.FromSeconds(20))).FailureType, Is.EqualTo(InvoiceSystemPE.Application.Comun.ErrorType.Forbidden));
                    Assert.That((await servicio.EliminarPerfilAsync(empresaCreada.Id, usuario.IdPublico, creado.Value.IdPublico)).FailureType, Is.EqualTo(InvoiceSystemPE.Application.Comun.ErrorType.Forbidden));
                    Assert.That(await db.Perfiles.AsNoTracking().AnyAsync(x => x.IdPublico == creado.Value.IdPublico && x.Nombre == datosPerfil.Nombre), Is.True);
                }
                await db.EmpresasUsuarios.IgnoreQueryFilters().Where(x => x.EmpresaId == empresaCreada.Id && x.UsuarioId == usuario.Id).ExecuteUpdateAsync(x => x.SetProperty(a => a.Activo, true));
                Assert.That((await servicio.EliminarPerfilAsync(empresaCreada.Id, usuario.IdPublico, creado.Value.IdPublico)).Status, Is.True);
            }

            using (var seguridadScope = fabrica.Services.CreateScope())
            {
                seguridadScope.ServiceProvider.GetRequiredService<IControlEmpresaActual>().Establecer(empresaCreada.Id);
                var seguridad = seguridadScope.ServiceProvider.GetRequiredService<ISeguridadService>();
                await using var bloqueo = new AppDbContext(opciones, new EmpresaActual());
                await using var transaccion = await bloqueo.Database.BeginTransactionAsync();
                await bloqueo.Cuentas.FromSql($"SELECT * FROM [Cuenta] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {cuentas[0].Id}").SingleAsync();
                var datosAcceso = new DatosNuevoAcceso("nuevo-invitado@example.invalid", "Nuevo", "Invitado", "Prueba", perfil.IdPublico);
                var solicitud = seguridad.AgregarUsuarioAsync(empresaCreada.Id, usuario.IdPublico, datosAcceso);
                await Task.Delay(150);
                Assert.That(solicitud.IsCompleted, Is.False);
                await bloqueo.Empresas.IgnoreQueryFilters().Where(x => x.Id == empresaCreada.Id).ExecuteUpdateAsync(x => x.SetProperty(e => e.Activo, false));
                await transaccion.CommitAsync();
                var resultadoAcceso = await solicitud.WaitAsync(TimeSpan.FromSeconds(20));
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(resultadoAcceso.Status, Is.False);
                    Assert.That(resultadoAcceso.FailureType, Is.EqualTo(InvoiceSystemPE.Application.Comun.ErrorType.NotFound));
                    Assert.That(await db.Usuarios.AsNoTracking().AnyAsync(x => x.Correo == datosAcceso.Correo), Is.False);
                }
            }

            // Se restablece solo el dato de la base temporal para probar la cuenta inactiva.
            await db.Empresas.IgnoreQueryFilters().Where(x => x.Id == empresaCreada.Id).ExecuteUpdateAsync(x => x.SetProperty(e => e.Activo, true));
            using (var permisosScope = fabrica.Services.CreateScope())
            {
                permisosScope.ServiceProvider.GetRequiredService<IControlEmpresaActual>().Establecer(empresaCreada.Id);
                var seguridad = permisosScope.ServiceProvider.GetRequiredService<ISeguridadService>();
                await using var bloqueo = new AppDbContext(opciones, new EmpresaActual());
                await using var transaccion = await bloqueo.Database.BeginTransactionAsync();
                await bloqueo.Cuentas.FromSql($"SELECT * FROM [Cuenta] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {cuentas[0].Id}").SingleAsync();
                var datosAcceso = new DatosNuevoAcceso("nuevo-invitado@example.invalid", "Nuevo", "Invitado", "Prueba", perfil.IdPublico);
                var solicitud = seguridad.AgregarUsuarioAsync(empresaCreada.Id, usuario.IdPublico, datosAcceso);
                await Task.Delay(150);
                Assert.That(solicitud.IsCompleted, Is.False);
                await bloqueo.EmpresasUsuarios.IgnoreQueryFilters().Where(x => x.EmpresaId == empresaCreada.Id && x.UsuarioId == usuario.Id).ExecuteUpdateAsync(x => x.SetProperty(a => a.Activo, false));
                await transaccion.CommitAsync();
                var sinPermiso = await solicitud.WaitAsync(TimeSpan.FromSeconds(20));
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(sinPermiso.Status, Is.False);
                    Assert.That(sinPermiso.FailureType, Is.EqualTo(InvoiceSystemPE.Application.Comun.ErrorType.Forbidden));
                    Assert.That(await db.Usuarios.AsNoTracking().AnyAsync(x => x.Correo == datosAcceso.Correo), Is.False);
                }
            }

            await db.EmpresasUsuarios.IgnoreQueryFilters().Where(x => x.EmpresaId == empresaCreada.Id && x.UsuarioId == usuario.Id).ExecuteUpdateAsync(x => x.SetProperty(a => a.Activo, true));
            using (var control = fabrica.Services.CreateScope())
            {
                control.ServiceProvider.GetRequiredService<IControlEmpresaActual>().Establecer(empresaCreada.Id);
                var datosAcceso = new DatosNuevoAcceso("nuevo-invitado@example.invalid", "Nuevo", "Invitado", "Prueba", perfil.IdPublico);
                var resultado = await control.ServiceProvider.GetRequiredService<ISeguridadService>().AgregarUsuarioAsync(empresaCreada.Id, usuario.IdPublico, datosAcceso);
                Assert.That(resultado.Status, Is.True, resultado.Message);
            }

            var segundoAdmin = await db.Usuarios.AsNoTracking().SingleAsync(x => x.Correo == "nuevo-invitado@example.invalid");
            var cuentaAjena = new Cuenta { Nombre = "Cuenta ajena", CorreoContacto = "ajena@example.invalid" };
            var perfilAjeno = new Perfil { Cuenta = cuentaAjena, Nombre = "Perfil ajeno" };
            var empresaAjena = new Empresa { Cuenta = cuentaAjena, Ruc = "20601030013", RazonSocial = "Empresa ajena", Direccion = "Av. Prueba 123", Ubigeo = "150122", Departamento = "LIMA", Provincia = "LIMA", Distrito = "MIRAFLORES" };
            var accesoHistoricoAjeno = new EmpresaUsuario { Empresa = empresaAjena, Perfil = perfilAjeno, UsuarioId = segundoAdmin.Id, Activo = false, BajaEl = DateTime.UtcNow };
            db.Add(accesoHistoricoAjeno);
            await db.SaveChangesAsync();
            using (var alcance = fabrica.Services.CreateScope())
            {
                alcance.ServiceProvider.GetRequiredService<IControlEmpresaActual>().Establecer(empresaCreada.Id);
                var intento = await alcance.ServiceProvider.GetRequiredService<ISeguridadService>().RestablecerAccesoAsync(empresaCreada.Id, usuario.IdPublico, segundoAdmin.IdPublico);
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(intento.FailureType, Is.EqualTo(InvoiceSystemPE.Application.Comun.ErrorType.Forbidden));
                    Assert.That(await db.Usuarios.AsNoTracking().Where(x => x.Id == segundoAdmin.Id).Select(x => x.PasswordHash).SingleAsync(), Is.EqualTo(segundoAdmin.PasswordHash));
                }
            }

            // Se elimina únicamente el vínculo de la base temporal para probar los casos sin otras cuentas.
            db.Remove(accesoHistoricoAjeno);
            await db.SaveChangesAsync();
            using (var perfiles = fabrica.Services.CreateScope())
            {
                perfiles.ServiceProvider.GetRequiredService<IControlEmpresaActual>().Establecer(empresaCreada.Id);
                var servicio = perfiles.ServiceProvider.GetRequiredService<ISeguridadService>();
                var creado = await servicio.CrearPerfilAsync(empresaCreada.Id, usuario.IdPublico, datosPerfil);
                Assert.That(creado.Status, Is.True, creado.Message);
                var perfilHistorico = await db.Perfiles.AsNoTracking().SingleAsync(x => x.IdPublico == creado.Value.IdPublico);
                await db.EmpresasUsuarios.IgnoreQueryFilters().Where(x => x.EmpresaId == empresaCreada.Id && x.UsuarioId == segundoAdmin.Id).ExecuteUpdateAsync(x => x.SetProperty(a => a.PerfilId, perfilHistorico.Id).SetProperty(a => a.Activo, false).SetProperty(a => a.BajaEl, DateTime.UtcNow));
                var eliminacion = await servicio.EliminarPerfilAsync(empresaCreada.Id, usuario.IdPublico, creado.Value.IdPublico);

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(eliminacion.FailureType, Is.EqualTo(InvoiceSystemPE.Application.Comun.ErrorType.Conflict));
                    Assert.That(await db.EmpresasUsuarios.IgnoreQueryFilters().AnyAsync(x => x.EmpresaId == empresaCreada.Id && x.UsuarioId == segundoAdmin.Id && x.PerfilId == perfilHistorico.Id && x.BajaEl != null), Is.True);
                }
                await db.EmpresasUsuarios.IgnoreQueryFilters().Where(x => x.EmpresaId == empresaCreada.Id && x.UsuarioId == segundoAdmin.Id).ExecuteUpdateAsync(x => x.SetProperty(a => a.PerfilId, perfil.Id).SetProperty(a => a.Activo, true).SetProperty(a => a.BajaEl, (DateTime?)null));
            }

            var codigoAnterior = new CodigoVerificacion { UsuarioId = segundoAdmin.Id, Proposito = PropositoCodigoVerificacion.RecuperacionClave, HashCodigo = "hash-ficticio", CreadoEl = DateTime.UtcNow, Expira = DateTime.UtcNow.AddMinutes(10) };
            db.CodigosVerificacion.Add(codigoAnterior);
            var desafioAnterior = new DesafioMfa { UsuarioId = segundoAdmin.Id, Expira = DateTime.UtcNow.AddMinutes(10) };
            db.DesafiosMfa.Add(desafioAnterior);
            await db.SaveChangesAsync();
            using (var restablecimiento = fabrica.Services.CreateScope())
            {
                restablecimiento.ServiceProvider.GetRequiredService<IControlEmpresaActual>().Establecer(empresaCreada.Id);
                await using var bloqueo = new AppDbContext(opciones, new EmpresaActual());
                await using var transaccion = await bloqueo.Database.BeginTransactionAsync();
                await bloqueo.Cuentas.FromSql($"SELECT * FROM [Cuenta] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {cuentas[0].Id}").SingleAsync();
                var solicitud = restablecimiento.ServiceProvider.GetRequiredService<ISeguridadService>().RestablecerAccesoAsync(empresaCreada.Id, usuario.IdPublico, segundoAdmin.IdPublico);
                await Task.Delay(150);
                Assert.That(solicitud.IsCompleted, Is.False);
                await bloqueo.EmpresasUsuarios.IgnoreQueryFilters().Where(x => x.EmpresaId == empresaCreada.Id && x.UsuarioId == usuario.Id).ExecuteUpdateAsync(x => x.SetProperty(a => a.Activo, false));
                await transaccion.CommitAsync();
                var rechazado = await solicitud.WaitAsync(TimeSpan.FromSeconds(20));

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(rechazado.Status, Is.False);
                    Assert.That(rechazado.FailureType, Is.EqualTo(InvoiceSystemPE.Application.Comun.ErrorType.Forbidden));
                    Assert.That(await db.Usuarios.AsNoTracking().Where(x => x.Id == segundoAdmin.Id).Select(x => x.PasswordHash).SingleAsync(), Is.EqualTo(segundoAdmin.PasswordHash));
                    Assert.That(await db.CodigosVerificacion.AsNoTracking().Where(x => x.Id == codigoAnterior.Id).Select(x => x.ConsumidoEl).SingleAsync(), Is.Null);
                    Assert.That(await db.DesafiosMfa.AsNoTracking().Where(x => x.Id == desafioAnterior.Id).Select(x => x.ConsumidoEl).SingleAsync(), Is.Null);
                }
            }

            await db.EmpresasUsuarios.IgnoreQueryFilters().Where(x => x.EmpresaId == empresaCreada.Id && x.UsuarioId == usuario.Id).ExecuteUpdateAsync(x => x.SetProperty(a => a.Activo, true));
            using (var restablecimiento = fabrica.Services.CreateScope())
            {
                restablecimiento.ServiceProvider.GetRequiredService<IControlEmpresaActual>().Establecer(empresaCreada.Id);
                var aceptado = await restablecimiento.ServiceProvider.GetRequiredService<ISeguridadService>().RestablecerAccesoAsync(empresaCreada.Id, usuario.IdPublico, segundoAdmin.IdPublico);
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(aceptado.Status, Is.True, aceptado.Message);
                    Assert.That(await db.Usuarios.AsNoTracking().Where(x => x.Id == segundoAdmin.Id).Select(x => x.PasswordHash).SingleAsync(), Is.Not.EqualTo(segundoAdmin.PasswordHash));
                    Assert.That(await db.CodigosVerificacion.AsNoTracking().Where(x => x.Id == codigoAnterior.Id).Select(x => x.ConsumidoEl).SingleAsync(), Is.Not.Null);
                    Assert.That(await db.DesafiosMfa.AsNoTracking().Where(x => x.Id == desafioAnterior.Id).Select(x => x.ConsumidoEl).SingleAsync(), Is.Not.Null);
                }
            }

            var codigoSoporte = new CodigoVerificacion { UsuarioId = segundoAdmin.Id, Proposito = PropositoCodigoVerificacion.RecuperacionClave, HashCodigo = "hash-ficticio", CreadoEl = DateTime.UtcNow, Expira = DateTime.UtcNow.AddMinutes(10) };
            db.CodigosVerificacion.Add(codigoSoporte);
            var desafioSoporte = new DesafioMfa { UsuarioId = segundoAdmin.Id, Expira = DateTime.UtcNow.AddMinutes(10) };
            db.DesafiosMfa.Add(desafioSoporte);
            await db.SaveChangesAsync();
            using (var soporte = fabrica.Services.CreateScope())
            {
                var resultado = await soporte.ServiceProvider.GetRequiredService<ISoporteCuentasService>().RestablecerAccesoAsync(segundoAdmin.Correo, "TICKET-PRUEBA");
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(resultado.Status, Is.True, resultado.Message);
                    Assert.That(await db.CodigosVerificacion.AsNoTracking().Where(x => x.Id == codigoSoporte.Id).Select(x => x.ConsumidoEl).SingleAsync(), Is.Not.Null);
                    Assert.That(await db.DesafiosMfa.AsNoTracking().Where(x => x.Id == desafioSoporte.Id).Select(x => x.ConsumidoEl).SingleAsync(), Is.Not.Null);
                }

                var codigoPerfil = new CodigoVerificacion { UsuarioId = segundoAdmin.Id, Proposito = PropositoCodigoVerificacion.RecuperacionClave, HashCodigo = "hash-ficticio", CreadoEl = DateTime.UtcNow, Expira = DateTime.UtcNow.AddMinutes(10) };
                var desafioPerfil = new DesafioMfa { UsuarioId = segundoAdmin.Id, Expira = DateTime.UtcNow.AddMinutes(10) };
                db.CodigosVerificacion.Add(codigoPerfil);
                db.DesafiosMfa.Add(desafioPerfil);
                await db.SaveChangesAsync();
                await db.Usuarios.Where(x => x.Id == segundoAdmin.Id).ExecuteUpdateAsync(x => x.SetProperty(u => u.HashTokenRecuperacionClave, "hash-ficticio").SetProperty(u => u.TokenRecuperacionClaveExpira, DateTime.UtcNow.AddMinutes(10)));
                using var perfilScope = fabrica.Services.CreateScope();
                var cambio = await perfilScope.ServiceProvider.GetRequiredService<IMiPerfilService>().CambiarClaveAsync(segundoAdmin.IdPublico, new CambioClave(resultado.Value.ClaveTemporal, "ClaveNuevaPrueba2026!"), null);

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(cambio.Status, Is.True, cambio.Message);
                    Assert.That(await db.CodigosVerificacion.AsNoTracking().Where(x => x.Id == codigoPerfil.Id).Select(x => x.ConsumidoEl).SingleAsync(), Is.Not.Null);
                    Assert.That(await db.DesafiosMfa.AsNoTracking().Where(x => x.Id == desafioPerfil.Id).Select(x => x.ConsumidoEl).SingleAsync(), Is.Not.Null);
                    Assert.That(await db.Usuarios.AsNoTracking().Where(x => x.Id == segundoAdmin.Id).Select(x => x.HashTokenRecuperacionClave).SingleAsync(), Is.Null);
                }
            }

            var codigosMfa = CodigosRecuperacion.Generar(2);
            await db.Usuarios.Where(x => x.Id == segundoAdmin.Id).ExecuteUpdateAsync(x => x.SetProperty(u => u.MfaHabilitado, true));
            db.CodigosRecuperacionMfa.AddRange(codigosMfa.Select(c => new CodigoRecuperacionMfa { UsuarioId = segundoAdmin.Id, HashCodigo = CodigosRecuperacion.Hash(c) }));
            var desafioDesactivacion = new DesafioMfa { UsuarioId = segundoAdmin.Id, Expira = DateTime.UtcNow.AddMinutes(10) };
            db.DesafiosMfa.Add(desafioDesactivacion);
            await db.SaveChangesAsync();
            using (var primeroMfa = fabrica.Services.CreateScope())
            using (var segundoMfa = fabrica.Services.CreateScope())
            {
                var desactivaciones = await Task.WhenAll(
                    primeroMfa.ServiceProvider.GetRequiredService<ISeguridadCuentaService>().DesactivarAsync(segundoAdmin.IdPublico, new SolicitudDesactivarMfa("ClaveNuevaPrueba2026!", codigosMfa[0])),
                    segundoMfa.ServiceProvider.GetRequiredService<ISeguridadCuentaService>().DesactivarAsync(segundoAdmin.IdPublico, new SolicitudDesactivarMfa("ClaveNuevaPrueba2026!", codigosMfa[1]))).WaitAsync(TimeSpan.FromSeconds(30));

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(desactivaciones.Count(x => x.Status), Is.EqualTo(1));
                    Assert.That(await db.DesafiosMfa.AsNoTracking().Where(x => x.Id == desafioDesactivacion.Id).Select(x => x.ConsumidoEl).SingleAsync(), Is.Not.Null);
                    Assert.That(await db.CodigosRecuperacionMfa.AsNoTracking().AnyAsync(x => x.UsuarioId == segundoAdmin.Id), Is.False);
                }
            }

            using (var adminUno = fabrica.Services.CreateScope())
            using (var adminDos = fabrica.Services.CreateScope())
            {
                adminUno.ServiceProvider.GetRequiredService<IControlEmpresaActual>().Establecer(empresaCreada.Id);
                adminDos.ServiceProvider.GetRequiredService<IControlEmpresaActual>().Establecer(empresaCreada.Id);
                var retiros = await Task.WhenAll(
                    adminUno.ServiceProvider.GetRequiredService<ISeguridadService>().QuitarAccesoAsync(empresaCreada.Id, usuario.IdPublico, segundoAdmin.IdPublico),
                    adminDos.ServiceProvider.GetRequiredService<ISeguridadService>().QuitarAccesoAsync(empresaCreada.Id, segundoAdmin.IdPublico, usuario.IdPublico)).WaitAsync(TimeSpan.FromSeconds(30));

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(retiros.Count(x => x.Status), Is.EqualTo(1));
                    Assert.That(await db.EmpresasUsuarios.IgnoreQueryFilters().CountAsync(x => x.EmpresaId == empresaCreada.Id && x.Activo && x.BajaEl == null && x.Usuario.Activo && x.Perfil.EsAdministrador), Is.EqualTo(1));
                }
            }

            await db.EmpresasUsuarios.IgnoreQueryFilters().Where(x => x.EmpresaId == empresaCreada.Id).ExecuteUpdateAsync(x => x.SetProperty(a => a.Activo, true).SetProperty(a => a.BajaEl, (DateTime?)null));
            using (var adminUno = fabrica.Services.CreateScope())
            using (var adminDos = fabrica.Services.CreateScope())
            {
                adminUno.ServiceProvider.GetRequiredService<IControlEmpresaActual>().Establecer(empresaCreada.Id);
                adminDos.ServiceProvider.GetRequiredService<IControlEmpresaActual>().Establecer(empresaCreada.Id);
                var salidas = await Task.WhenAll(
                    adminUno.ServiceProvider.GetRequiredService<IEmpresasService>().SalirAsync(empresaCreada.Id, usuario.IdPublico),
                    adminDos.ServiceProvider.GetRequiredService<IEmpresasService>().SalirAsync(empresaCreada.Id, segundoAdmin.IdPublico)).WaitAsync(TimeSpan.FromSeconds(30));

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(salidas.Count(x => x.Status), Is.EqualTo(1));
                    Assert.That(await db.EmpresasUsuarios.IgnoreQueryFilters().CountAsync(x => x.EmpresaId == empresaCreada.Id && x.Activo && x.BajaEl == null && x.Usuario.Activo && x.Perfil.EsAdministrador), Is.EqualTo(1));
                }
            }

            // Un administrador con usuario inactivo no debe contar como alternativa de acceso.
            await db.EmpresasUsuarios.IgnoreQueryFilters().Where(x => x.EmpresaId == empresaCreada.Id).ExecuteUpdateAsync(x => x.SetProperty(a => a.Activo, true).SetProperty(a => a.BajaEl, (DateTime?)null));
            await db.Usuarios.Where(x => x.Id == segundoAdmin.Id).ExecuteUpdateAsync(x => x.SetProperty(u => u.Activo, false));
            using (var ultimoAdmin = fabrica.Services.CreateScope())
            {
                ultimoAdmin.ServiceProvider.GetRequiredService<IControlEmpresaActual>().Establecer(empresaCreada.Id);
                var salida = await ultimoAdmin.ServiceProvider.GetRequiredService<IEmpresasService>().SalirAsync(empresaCreada.Id, usuario.IdPublico);
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(salida.Status, Is.False);
                    Assert.That(salida.FailureType, Is.EqualTo(InvoiceSystemPE.Application.Comun.ErrorType.Conflict));
                }
            }

            await db.Usuarios.Where(x => x.Id == segundoAdmin.Id).ExecuteUpdateAsync(x => x.SetProperty(u => u.Activo, true));

            // El servicio conserva la cuenta cargada; el cambio externo debe revalidarse en SQL.
            await db.Cuentas.Where(x => x.Id == cuentas[0].Id).ExecuteUpdateAsync(x => x.SetProperty(c => c.Activo, false));
            Assert.That(primero.ServiceProvider.GetRequiredService<AppDbContext>().Cuentas.Local.Single(x => x.Id == cuentas[0].Id).Activo, Is.True);
            var segundaEmpresa = datos with { Ruc = "20601030013", RazonSocial = "Otra empresa" };
            var intentoConCuentaInactiva = await primero.ServiceProvider.GetRequiredService<IEmpresasService>().RegistrarAsync(usuario.IdPublico, segundaEmpresa);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(intentoConCuentaInactiva.Status, Is.False);
                Assert.That(intentoConCuentaInactiva.FailureType, Is.EqualTo(InvoiceSystemPE.Application.Comun.ErrorType.Forbidden));
                Assert.That(await db.Empresas.IgnoreQueryFilters().CountAsync(x => x.CuentaId == cuentas[0].Id), Is.EqualTo(1));
            }
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
}