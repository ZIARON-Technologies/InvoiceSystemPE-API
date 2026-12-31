using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

/// <summary>
/// Crea el contexto para las herramientas de EF Core (<c>dotnet ef migrations add</c>, <c>database update</c> y el bundle
/// de migraciones) sin arrancar la API: así el job de migraciones en Azure no necesita la configuración completa de la
/// aplicación (correo, llaves, JWT), solo la cadena de conexión. Esta la toma de las variables de entorno
/// (<c>ConnectionStrings__Default</c>) o, en la PC, de los user-secrets de la API; el bundle también acepta
/// <c>--connection</c>.
/// </summary>
public sealed class AppDbContextDesignTimeFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    /// <summary>Identificador de los user-secrets de la API (los mismos que usa el Worker); no es un secreto.</summary>
    private const string IdConfiguracionLocalApi = "6210f47e-50ca-49ab-98dd-7632316aedaf";

    /// <summary>Nombre de la cadena de conexión.</summary>
    private const string NombreCadena = "Default";

    /// <summary>
    /// Cadena para cuando no hay ninguna configurada: basta para crear migraciones, que no se conectan a la base.
    /// </summary>
    private const string CadenaSinBase = "Server=localhost;Database=InvoiceSystemPE;Integrated Security=True;TrustServerCertificate=True";

    /// <summary>Crea el contexto con la cadena de conexión configurada.</summary>
    /// <param name="args">Argumentos de la herramienta (no se usan).</param>
    /// <returns>El contexto de la base.</returns>
    public AppDbContext CreateDbContext(string[] args)
    {
        var configuracion = new ConfigurationBuilder()
            .AddUserSecrets(IdConfiguracionLocalApi)
            .AddEnvironmentVariables()
            .Build();
        var cadena = configuracion.GetConnectionString(NombreCadena);
        var opciones = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(string.IsNullOrWhiteSpace(cadena) ? CadenaSinBase : cadena)
            .Options;

        return new AppDbContext(opciones, new EmpresaActual());
    }
}