using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.IntegrationTests.Infraestructura;

/// <summary>Pruebas de exclusión mutua de tarjetas en una base temporal SQL Server LocalDB.</summary>
[TestFixture]
public sealed class TarjetasPagoSqlTests
{
    /// <summary>Dos reservas simultáneas crean una tarjeta y permiten un solo intento de eliminación.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Reserva_y_eliminacion_concurrentes_son_unicas()
    {
        var nombre = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var cadena = $"Server=(localdb)\\MSSQLLocalDB;Database={nombre};Integrated Security=true;TrustServerCertificate=true";
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(cadena).Options;
        await using var db = new AppDbContext(opciones, new EmpresaActual());
        try
        {
            await db.Database.MigrateAsync();
            var cuenta = new Cuenta { Nombre = "Cuenta temporal", CorreoContacto = "cuenta@example.invalid", Activo = true };
            db.Cuentas.Add(cuenta);
            await db.SaveChangesAsync();
            var textoAceptado = "Condiciones: renovación, Perú, S/ y carácter 𐐷";
            var bytesAceptados = System.Text.Encoding.UTF8.GetBytes(textoAceptado);
            var huellaAceptada = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytesAceptados));
            var clave = Guid.NewGuid();
            var usuario = Guid.NewGuid();
            TarjetaPago Nueva()
            {
                return new TarjetaPago { CuentaId = cuenta.Id, ClaveIdempotencia = clave, Estado = EstadoTarjetaPago.Preparando, AceptadoPor = usuario, AceptadoEl = DateTime.UtcNow, VersionCondiciones = "prueba", TextoCondicionesUtf8 = bytesAceptados, HuellaCondiciones = huellaAceptada, UrlCondiciones = "https://ejemplo.invalid/condiciones" };
            }

            await using var primero = new AppDbContext(opciones, new EmpresaActual());
            await using var segundo = new AppDbContext(opciones, new EmpresaActual());
            var reservas = await Task.WhenAll(new TarjetasPagoRepository(primero).ReservarAsync(Nueva()), new TarjetasPagoRepository(segundo).ReservarAsync(Nueva())).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(reservas.Count(x => x.Creada), Is.EqualTo(1));
                Assert.That(reservas[0].Tarjeta.Id, Is.EqualTo(reservas[1].Tarjeta.Id));
            }
            var tarjetaId = reservas[0].Tarjeta.IdPublico;
            var repo = new TarjetasPagoRepository(db);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(await repo.GuardarClienteAsync(reservas[0].Tarjeta.Id, "cifrado-cliente"), Is.True);
                Assert.That(await repo.ActivarAsync(reservas[0].Tarjeta.Id, "cifrado-tarjeta", "Visa", "1234"), Is.True);
                Assert.That(await repo.DeshabilitarAsync(cuenta.Id, tarjetaId, DateTime.UtcNow), Is.True);
            }

            var eliminaciones = await Task.WhenAll(new TarjetasPagoRepository(primero).ReservarEliminacionAsync(cuenta.Id, tarjetaId, DateTime.UtcNow), new TarjetasPagoRepository(segundo).ReservarEliminacionAsync(cuenta.Id, tarjetaId, DateTime.UtcNow)).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(eliminaciones.Count(x => x), Is.EqualTo(1));
                Assert.That(await repo.ConfirmarEliminacionAsync(cuenta.Id, tarjetaId, DateTime.UtcNow), Is.True);
            }
            var resultado = await db.Set<TarjetaPago>().AsNoTracking().SingleAsync(x => x.IdPublico == tarjetaId);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(System.Text.Encoding.UTF8.GetString(resultado.TextoCondicionesUtf8), Is.EqualTo(textoAceptado));
                Assert.That(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(resultado.TextoCondicionesUtf8)), Is.EqualTo(huellaAceptada));
                Assert.That(resultado.TarjetaProtegida, Is.Null);
                Assert.That(resultado.EliminacionConfirmadaEl, Is.Not.Null);
            }
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
}