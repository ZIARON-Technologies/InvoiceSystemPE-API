using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Sunat.Client;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace InvoiceSystemPE.Sunat.ServiceCollection;

/// <summary>
/// Registro de los servicios de la capa Sunat en el contenedor de dependencias.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registra los servicios de la capa Sunat: XML y firma (<see cref="IXmlGenerator"/>) y envío a SUNAT
    /// (<see cref="ISunatService"/>). La configuración se lee de la sección <c>Sunat</c> (<see cref="SunatOptions"/>).
    /// </summary>
    /// <param name="services">Valor de entrada 'services'.</param>
    /// <param name="configuration">Valor de entrada 'configuration'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static IServiceCollection AddSunatServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<SunatOptions>(configuration.GetSection(SunatOptions.Section));
        services.Configure<SunatDespatchAdviceOptions>(configuration.GetSection(SunatDespatchAdviceOptions.Section));
        services.AddSingleton<XmlGenerator>();
        services.AddSingleton<IXmlGenerator>(provider => provider.GetRequiredService<XmlGenerator>());
        services.AddSingleton<IBatchXmlGenerator>(provider => provider.GetRequiredService<XmlGenerator>());
        services.AddSingleton<IDespatchAdviceXmlGenerator>(provider => provider.GetRequiredService<XmlGenerator>());

        // HttpClient tipado: el tiempo de espera lo controla SunatSoapClient con SunatOptions.WaitSeconds.
        services.AddHttpClient<SunatSoapClient>(c => c.Timeout = Timeout.InfiniteTimeSpan);
        services.AddTransient<ISunatService, SunatService>();
        services.AddHttpClient<ISunatDespatchAdviceService, SunatDespatchAdviceService>();

        return services;
    }
}