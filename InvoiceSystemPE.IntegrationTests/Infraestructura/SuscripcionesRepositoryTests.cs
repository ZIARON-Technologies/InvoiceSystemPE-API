using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.IntegrationTests.Infraestructura;

[TestFixture]
public class SuscripcionesRepositoryTests
{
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
        var consumos = await repositorio.ConsumosAsync(cuenta.Id, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));

        Assert.That(consumos.Usuarios, Is.EqualTo(2));
        Assert.That(await repositorio.UsuarioUsaCupoAsync(cuenta.Id, invitada.Id), Is.True);
        Assert.That(await repositorio.UsuarioUsaCupoAsync(cuenta.Id, retirada.Id), Is.False);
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