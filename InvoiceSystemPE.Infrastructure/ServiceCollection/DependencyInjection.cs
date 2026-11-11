using Microsoft.Extensions.DependencyInjection;

namespace InvoiceSystemPE.Infrastructure.ServiceCollection;

public static class DependencyInjection
{
    /// <summary>Registra los servicios de la capa Infrastructure (datos, almacenamiento, secretos y correo).</summary>
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services)
    {
        // Los servicios se irán registrando aquí conforme se implementen.
        return services;
    }
}
