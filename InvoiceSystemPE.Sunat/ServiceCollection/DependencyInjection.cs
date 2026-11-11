using Microsoft.Extensions.DependencyInjection;

namespace InvoiceSystemPE.Sunat.ServiceCollection;

public static class DependencyInjection
{
    /// <summary>Registra los servicios de la capa Sunat (XML, firma, envío y CDR).</summary>
    public static IServiceCollection AddSunatServices(this IServiceCollection services)
    {
        // Los servicios se irán registrando aquí conforme se implementen.
        return services;
    }
}
