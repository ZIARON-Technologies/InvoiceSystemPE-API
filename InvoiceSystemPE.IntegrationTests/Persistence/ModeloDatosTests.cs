using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.IntegrationTests.Persistence;

/// <summary>
/// Valida el modelo de EF Core sin conectarse a una base de datos:
/// que sea coherente, que coincida con las migraciones y que aísle los datos por empresa.
/// </summary>
[TestFixture]
public class ModeloDatosTests
{

    /// <summary>
    /// Crea el recurso solicitado.
    /// </summary>
    /// <param name="empresaActual">Valor de entrada 'empresaActual'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static AppDbContext CrearContexto(EmpresaActual empresaActual)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=sin-conexion;Database=InvoiceSystemPE;Trusted_Connection=True")
            .Options;

        return new AppDbContext(options, empresaActual);
    }

    /// <summary>
    /// Comprueba que el modelo incluya entidades esenciales de facturación y pagos.
    /// </summary>
    [Test]
    public void El_modelo_incluye_las_entidades_esenciales()
    {
        using var contexto = CrearContexto(new EmpresaActual());

        var entidades = contexto.Model.GetEntityTypes().Select(x => x.ClrType.Name).ToHashSet();

        Assert.That(entidades, Does.Contain("Empresa").And.Contain("Suscripcion").And.Contain("OrdenContratacion").And.Contain("TarjetaPago").And.Contain("AutorizacionRenovacion"));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Las_migraciones_estan_al_dia_con_el_modelo()
    {
        using var contexto = CrearContexto(new EmpresaActual());

        Assert.That(contexto.Database.HasPendingModelChanges(), Is.False,
            "El modelo cambió y falta crear una migración (dotnet ef migrations add ...).");
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Toda_entidad_de_empresa_tiene_filtro_por_empresa()
    {
        using var contexto = CrearContexto(new EmpresaActual());

        var sinFiltro = contexto.Model.GetEntityTypes()
            .Where(t => typeof(IPerteneceAEmpresa).IsAssignableFrom(t.ClrType))
            .Where(t => t.GetDeclaredQueryFilters().Count == 0)
            .Select(t => t.ClrType.Name)
            .ToList();

        Assert.That(sinFiltro, Is.Empty);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Las_consultas_filtran_por_la_empresa_activa()
    {
        var empresaActual = new EmpresaActual();
        empresaActual.Establecer(7);
        using var contexto = CrearContexto(empresaActual);

        var sql = contexto.Comprobantes.ToQueryString();

        Assert.That(sql, Does.Contain("[EmpresaId] = @"));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Ninguna_tabla_guarda_secretos()
    {
        using var contexto = CrearContexto(new EmpresaActual());
        string[] prohibidas = ["ClaveSol", "Password", "Contrasena", "CertificadoPfx", "Pfx"];
        string[] permitidas = ["PasswordHash", "SecretoClaveSol"]; // hash y nombre del secreto en Key Vault

        var sospechosas = contexto.Model.GetEntityTypes()
            .SelectMany(t => t.GetProperties().Select(p => p.Name))
            .Where(nombre => !permitidas.Contains(nombre))
            .Where(nombre => prohibidas.Any(p => nombre.Contains(p, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        Assert.That(sospechosas, Is.Empty);
    }
}