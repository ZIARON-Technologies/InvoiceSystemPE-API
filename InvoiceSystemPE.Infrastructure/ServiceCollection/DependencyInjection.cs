using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace InvoiceSystemPE.Infrastructure.ServiceCollection;

public static class DependencyInjection
{
    /// <summary>Registra los servicios de la capa Infrastructure (datos, almacenamiento, secretos y correo).</summary>
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        // La cadena de conexión viene de user-secrets (local) o de Key Vault / variables de entorno (Azure).
        // Nunca va en appsettings.json si lleva contraseña.
        var cadena = configuration.GetConnectionString("Default");

        services.AddScoped<EmpresaActual>();
        services.AddScoped<IEmpresaActual>(sp => sp.GetRequiredService<EmpresaActual>());
        services.AddDbContext<AppDbContext>(options => options.UseSqlServer(cadena));

        return services;
    }
}
