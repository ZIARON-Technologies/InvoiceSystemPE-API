using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.IntegrationTests.Infraestructura;

/// <summary>Verifica destinos bancarios y auditoría sobre SQL Server.</summary>
[TestFixture]
public sealed class DestinosTransferenciaSqlTests
{
    private sealed class ClienteFalso : IClienteActual
    {
        public string Ip { get; } = null;
        public string Navegador { get; } = null;
    }

    /// <summary>Dos desactivaciones simultáneas producen una sola auditoría.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Destino_se_desactiva_una_sola_vez_y_se_conserva()
    {
        var nombre = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var cadena = $"Server=(localdb)\\MSSQLLocalDB;Database={nombre};Integrated Security=true;TrustServerCertificate=true";
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(cadena).Options;
        await using var db = new AppDbContext(opciones, new EmpresaActual());
        try
        {
            await db.Database.MigrateAsync();
            var operador = new Usuario { Correo = "operador@example.invalid", Nombres = "Operador", ApellidoPaterno = "Prueba", ApellidoMaterno = "Prueba", PasswordHash = "hash-ficticio", Activo = true, MfaHabilitado = true };
            db.Add(new PermisoPlataformaUsuario { Usuario = operador, Codigo = PermisosPlataforma.PagosConfigurar });
            await db.SaveChangesAsync();
            var destinatario = new Usuario { Correo = "destinatario@example.invalid", Nombres = "Destino", ApellidoPaterno = "Prueba", ApellidoMaterno = "Prueba", PasswordHash = "hash-ficticio", Activo = true, MfaHabilitado = true };
            db.AddRange(destinatario, new PermisoPlataformaUsuario { UsuarioId = operador.Id, Codigo = PermisosPlataforma.PermisosAdministrar, ExpiraEl = DateTime.UtcNow.AddMinutes(-1) });
            await db.SaveChangesAsync();
            var repoPermisos = new PermisosPlataformaRepository(db);
            var cambioVencido = await repoPermisos.CambiarAsync(operador.IdPublico, destinatario.IdPublico, PermisosPlataforma.PagosResolver, true, null, "Prueba", DateTime.UtcNow.AddMinutes(-5));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(cambioVencido, Is.False);
                Assert.That(await db.Set<PermisoPlataformaUsuario>().AnyAsync(x => x.UsuarioId == destinatario.Id), Is.False);
            }

            var banco = new EntidadFinanciera { Codigo = "BANCO-PRUEBA", Nombre = "Banco de prueba" };
            db.Add(banco);
            await db.SaveChangesAsync();
            var destino = new DestinoTransferencia { EntidadFinancieraId = banco.Id, Entidad = "Nombre desactualizado", Titular = "Titular de prueba", Moneda = "PEN", NumeroCuenta = "123456789" };
            Auditoria CrearAuditoria(string accion)
            {
                return new Auditoria { UsuarioId = operador.Id, Accion = accion, Entidad = nameof(DestinoTransferencia), EntidadId = destino.IdPublico.ToString(), Fecha = DateTime.UtcNow };
            }

            using (Assert.EnterMultipleScope())
            {
                Assert.That(await new DestinosTransferenciaRepository(db, new ClienteFalso()).CrearAsync(destino, CrearAuditoria("prueba.crear")), Is.True);
                Assert.That((await db.Set<DestinoTransferencia>().AsNoTracking().SingleAsync(x => x.Id == destino.Id)).Entidad, Is.EqualTo("Banco de prueba"));
            }
            await using var primero = new AppDbContext(opciones, new EmpresaActual());
            await using var segundo = new AppDbContext(opciones, new EmpresaActual());
            var resultados = await Task.WhenAll(
                new DestinosTransferenciaRepository(primero, new ClienteFalso()).DesactivarAsync(destino.IdPublico, CrearAuditoria("prueba.desactivar")),
                new DestinosTransferenciaRepository(segundo, new ClienteFalso()).DesactivarAsync(destino.IdPublico, CrearAuditoria("prueba.desactivar"))).WaitAsync(TimeSpan.FromSeconds(30));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(resultados.Count(x => x), Is.EqualTo(1));
                Assert.That((await db.Set<DestinoTransferencia>().AsNoTracking().SingleAsync(x => x.Id == destino.Id)).Activo, Is.False);
                Assert.That(await db.Auditorias.AsNoTracking().CountAsync(x => x.Accion == "prueba.desactivar"), Is.EqualTo(1));
            }
            var repoCupones = new CuponesRepository(db);
            var cupon = new CuponPromocional { Codigo = "PROMO-PRUEBA", Porcentaje = 10, VigenteDesde = DateTime.UtcNow.AddDays(-1), VigenteHasta = DateTime.UtcNow.AddDays(1) };
            Assert.That(await repoCupones.CrearAsync(cupon, null, null, CrearAuditoria("prueba.cupon.crear")), Is.True);
            await using (var contextoCuponA = new AppDbContext(opciones, new EmpresaActual()))
            await using (var contextoCuponB = new AppDbContext(opciones, new EmpresaActual()))
            {
#pragma warning disable S9415
                CuponPromocional NuevoCupon() => new() { Codigo = "SIMULTANEO", Porcentaje = 10, VigenteDesde = DateTime.UtcNow.AddMinutes(-1), VigenteHasta = DateTime.UtcNow.AddDays(1) };
#pragma warning restore S9415

                var creaciones = await Task.WhenAll(
                    new CuponesRepository(contextoCuponA).CrearAsync(NuevoCupon(), null, null, CrearAuditoria("prueba.cupon.simultaneo")),
                    new CuponesRepository(contextoCuponB).CrearAsync(NuevoCupon(), null, null, CrearAuditoria("prueba.cupon.simultaneo"))).WaitAsync(TimeSpan.FromSeconds(20));
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(creaciones.Count(x => x), Is.EqualTo(1));
                    Assert.That(await db.Set<CuponPromocional>().AsNoTracking().CountAsync(x => x.Codigo == "SIMULTANEO"), Is.EqualTo(1));
                    Assert.That(await db.Auditorias.AsNoTracking().CountAsync(x => x.Accion == "prueba.cupon.simultaneo"), Is.EqualTo(1));
                }
            }

            await db.Set<PermisoPlataformaUsuario>().Where(x => x.UsuarioId == operador.Id).ExecuteUpdateAsync(x => x.SetProperty(p => p.ExpiraEl, DateTime.UtcNow.AddMinutes(-1)));
            var auditoriaAnterior = CrearAuditoria("prueba.crear");
            auditoriaAnterior.Fecha = DateTime.UtcNow.AddMinutes(-5);
            var destinoConPermisoVencido = new DestinoTransferencia { EntidadFinancieraId = banco.Id, Titular = "Titular", Moneda = "PEN", NumeroCuenta = "123456789" };
            using (Assert.EnterMultipleScope())
            {
                Assert.That(await new DestinosTransferenciaRepository(db, new ClienteFalso()).CrearAsync(destinoConPermisoVencido, auditoriaAnterior), Is.False);
                Assert.That(await db.Set<DestinoTransferencia>().CountAsync(), Is.EqualTo(1));
            }
            await db.Set<PermisoPlataformaUsuario>().Where(x => x.UsuarioId == operador.Id).ExecuteUpdateAsync(x => x.SetProperty(p => p.Activo, false));
            var cuponDenegado = new CuponPromocional { Codigo = "PROMO-DENEGADA", Porcentaje = 10, VigenteDesde = DateTime.UtcNow };
            using (Assert.EnterMultipleScope())
            {
                Assert.That(await repoCupones.CrearAsync(cuponDenegado, null, null, CrearAuditoria("prueba.cupon.denegado")), Is.False);
                Assert.That(await repoCupones.DesactivarAsync(cupon.IdPublico, CrearAuditoria("prueba.cupon.denegado")), Is.False);
                Assert.That((await db.Set<CuponPromocional>().AsNoTracking().SingleAsync(x => x.Id == cupon.Id)).Activo, Is.True);
                Assert.That(await db.Auditorias.CountAsync(x => x.Accion == "prueba.cupon.denegado"), Is.Zero);
            }
            var repoEntidades = new EntidadesFinancierasRepository(db, new ClienteFalso());
            var entidadNoAutorizada = new EntidadFinanciera { Codigo = "BANCO-DENEGADO", Nombre = "Entidad denegada" };
            using (Assert.EnterMultipleScope())
            {
                Assert.That(await repoEntidades.CrearAsync(entidadNoAutorizada, CrearAuditoria("prueba.entidad.crear")), Is.False);
                Assert.That(await repoEntidades.ActualizarAsync(banco.IdPublico, "Nombre denegado", false, CrearAuditoria("prueba.entidad.actualizar")), Is.False);
                Assert.That((await db.Set<EntidadFinanciera>().AsNoTracking().SingleAsync(x => x.Id == banco.Id)).Nombre, Is.EqualTo("Banco de prueba"));
                Assert.That(await db.Auditorias.CountAsync(x => x.Accion.StartsWith("prueba.entidad.")), Is.Zero);
            }
            var otro = new DestinoTransferencia { EntidadFinancieraId = banco.Id, Entidad = "Otra entidad", Titular = "Titular", Moneda = "PEN", NumeroCuenta = "123456789" };
            Assert.That(await new DestinosTransferenciaRepository(db, new ClienteFalso()).CrearAsync(otro, CrearAuditoria("prueba.crear")), Is.False);
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
}