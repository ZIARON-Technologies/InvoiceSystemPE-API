using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Sunat.Client;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace InvoiceSystemPE.Sunat.ServiceCollection;

public static class DependencyInjection
{
    /// <summary>
    /// Registra los servicios de la capa Sunat: XML y firma (<see cref="IGeneradorXml"/>) y envío a SUNAT
    /// (<see cref="IServicioSunat"/>). La configuración se lee de la sección <c>Sunat</c> (<see cref="OpcionesSunat"/>).
    /// </summary>
    /// <param name="services">Valor de entrada 'services'.</param>
    /// <param name="configuration">Valor de entrada 'configuration'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static IServiceCollection AddSunatServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<OpcionesSunat>(configuration.GetSection(OpcionesSunat.Seccion));
        services.Configure<OpcionesGreSunat>(configuration.GetSection(OpcionesGreSunat.Seccion));
        services.AddSingleton<GeneradorXml>();
        services.AddSingleton<IGeneradorXml>(provider => provider.GetRequiredService<GeneradorXml>());
        services.AddSingleton<IGeneradorLotesXml>(provider => provider.GetRequiredService<GeneradorXml>());
        services.AddSingleton<IGeneradorGreXml>(provider => provider.GetRequiredService<GeneradorXml>());

        // HttpClient tipado: el tiempo de espera lo controla ClienteSoapSunat con OpcionesSunat.SegundosEspera.
        services.AddHttpClient<ClienteSoapSunat>(c => c.Timeout = Timeout.InfiniteTimeSpan);
        services.AddTransient<IServicioSunat, ServicioSunat>();
        services.AddHttpClient<IServicioGreSunat, ServicioGreSunat>();

        return services;
    }
}