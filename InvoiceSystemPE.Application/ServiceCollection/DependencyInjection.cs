using Microsoft.Extensions.DependencyInjection;

namespace InvoiceSystemPE.Application.ServiceCollection;

public static class DependencyInjection
{
    /// <summary>Registra los servicios de la capa Application (casos de uso).</summary>
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        // Los servicios se irán registrando aquí conforme se implementen.
        return services;
    }
}
