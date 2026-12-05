using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.IntegrationTests.Infraestructura;

/// <summary>Verifica la autorización y la toma concurrente de la continuación 3DS en SQL Server.</summary>
[TestFixture]
public sealed class Continuacion3DSSqlTests
{
    private sealed class RelojControlado(DateTimeOffset ahora) : TimeProvider
    {
        public DateTimeOffset Ahora { get; set; } = ahora;

        public override DateTimeOffset GetUtcNow()
        {
            return Ahora;
        }
    }

    /// <summary>La titularidad y el vencimiento se comprueban después de esperar el bloqueo de cuenta.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Continuacion_revalida_titular_y_vencimiento_bajo_bloqueo()
    {
        var nombre = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var cadena = $"Server=(localdb)\\MSSQLLocalDB;Database={nombre};Integrated Security=true;TrustServerCertificate=true";
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(cadena).Options;
        await using var db = new AppDbContext(opciones, new EmpresaActual());
        try
        {
            await db.Database.MigrateAsync();
            var ahora = DateTimeOffset.UtcNow;
            var reloj = new RelojControlado(ahora);
            var plan = await db.Planes.SingleAsync(x => x.Codigo == "BASICO");
            var cuenta = new Cuenta { Nombre = "Cuenta", CorreoContacto = "titular@example.invalid", Activo = true };
            var titular = new Usuario { Correo = "titular@example.invalid", Nombres = "Titular", ApellidoPaterno = "Prueba", ApellidoMaterno = "Prueba", PasswordHash = "hash-ficticio", Activo = true };
            var empresa = new Empresa { Cuenta = cuenta, Ruc = "20131312955", RazonSocial = "Empresa", Direccion = "Dirección", Departamento = "Lima", Provincia = "Lima", Distrito = "Lima", Ubigeo = "150101", Activo = true };
            var orden = new OrdenContratacion { Cuenta = cuenta, Plan = plan, CodigoPlan = plan.Codigo, NombrePlan = plan.Nombre, Ciclo = "Mensual", Importe = plan.PrecioMensual, ClaveIdempotencia = Guid.NewGuid() };
            var huella = new string('A', 64);
            var intento = new IntentoPago { Orden = orden, AceptadoPor = titular.IdPublico, ExpiraEl = ahora.UtcDateTime.AddMinutes(1), Medio = MedioIntentoPago.CargoTokenizado, Estado = EstadoIntentoPago.RequiereAutenticacion, HuellaAutenticacion = huella };
            db.AddRange(empresa, new CuentaUsuario { Cuenta = cuenta, Usuario = titular, EsPropietario = true }, intento);
            await db.SaveChangesAsync();

            await using (var verificacion = new AppDbContext(opciones, new EmpresaActual()))
            {
                var repositorio = new IntentosPagoRepository(verificacion, reloj);
                Assert.That(await repositorio.TomarContinuacionAutenticacionAsync(cuenta.Id, empresa.Id, Guid.NewGuid(), intento.Id, huella), Is.False);
                await db.Usuarios.Where(x => x.Id == titular.Id).ExecuteUpdateAsync(x => x.SetProperty(u => u.Activo, false));
                Assert.That(await repositorio.TomarContinuacionAutenticacionAsync(cuenta.Id, empresa.Id, titular.IdPublico, intento.Id, huella), Is.False);
                await db.Usuarios.Where(x => x.Id == titular.Id).ExecuteUpdateAsync(x => x.SetProperty(u => u.Activo, true));
                await db.Empresas.IgnoreQueryFilters().Where(x => x.Id == empresa.Id).ExecuteUpdateAsync(x => x.SetProperty(e => e.Activo, false));
                Assert.That(await repositorio.TomarContinuacionAutenticacionAsync(cuenta.Id, empresa.Id, titular.IdPublico, intento.Id, huella), Is.False);
                await db.Empresas.IgnoreQueryFilters().Where(x => x.Id == empresa.Id).ExecuteUpdateAsync(x => x.SetProperty(e => e.Activo, true));
                await db.Cuentas.Where(x => x.Id == cuenta.Id).ExecuteUpdateAsync(x => x.SetProperty(c => c.Activo, false));
                Assert.That(await repositorio.TomarContinuacionAutenticacionAsync(cuenta.Id, empresa.Id, titular.IdPublico, intento.Id, huella), Is.False);
                await db.Cuentas.Where(x => x.Id == cuenta.Id).ExecuteUpdateAsync(x => x.SetProperty(c => c.Activo, true));
            }
            await using (var bloqueo = new AppDbContext(opciones, new EmpresaActual()))
            await using (var operacion = new AppDbContext(opciones, new EmpresaActual()))
            await using (var transaccion = await bloqueo.Database.BeginTransactionAsync())
            {
                await bloqueo.Cuentas.FromSqlInterpolated($"SELECT * FROM [Cuenta] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {cuenta.Id}").SingleAsync();
                var pendiente = new IntentosPagoRepository(operacion, reloj).TomarContinuacionAutenticacionAsync(cuenta.Id, empresa.Id, titular.IdPublico, intento.Id, huella);
                await Task.Delay(150);
                Assert.That(pendiente.IsCompleted, Is.False);
                await bloqueo.CuentasUsuarios.Where(x => x.CuentaId == cuenta.Id).ExecuteUpdateAsync(x => x.SetProperty(c => c.EsPropietario, false));
                await transaccion.CommitAsync();
                Assert.That(await pendiente.WaitAsync(TimeSpan.FromSeconds(20)), Is.False);
            }

            await db.CuentasUsuarios.Where(x => x.CuentaId == cuenta.Id).ExecuteUpdateAsync(x => x.SetProperty(c => c.EsPropietario, true));
            await using (var bloqueo = new AppDbContext(opciones, new EmpresaActual()))
            await using (var operacion = new AppDbContext(opciones, new EmpresaActual()))
            await using (var transaccion = await bloqueo.Database.BeginTransactionAsync())
            {
                await bloqueo.Cuentas.FromSqlInterpolated($"SELECT * FROM [Cuenta] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {cuenta.Id}").SingleAsync();
                var pendiente = new IntentosPagoRepository(operacion, reloj).TomarContinuacionAutenticacionAsync(cuenta.Id, empresa.Id, titular.IdPublico, intento.Id, huella);
                await Task.Delay(150);
                Assert.That(pendiente.IsCompleted, Is.False);
                reloj.Ahora = ahora.AddMinutes(2);
                await transaccion.CommitAsync();
                Assert.That(await pendiente.WaitAsync(TimeSpan.FromSeconds(20)), Is.False);
            }

            reloj.Ahora = ahora;
            await using var primero = new AppDbContext(opciones, new EmpresaActual());
            await using var segundo = new AppDbContext(opciones, new EmpresaActual());
            var resultados = await Task.WhenAll(
                new IntentosPagoRepository(primero, reloj).TomarContinuacionAutenticacionAsync(cuenta.Id, empresa.Id, titular.IdPublico, intento.Id, huella),
                new IntentosPagoRepository(segundo, reloj).TomarContinuacionAutenticacionAsync(cuenta.Id, empresa.Id, titular.IdPublico, intento.Id, huella)).WaitAsync(TimeSpan.FromSeconds(20));
            Assert.That(resultados.Count(x => x), Is.EqualTo(1));
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
}