using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.Pagos;
using InvoiceSystemPE.Infrastructure.ServiceCollection;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace InvoiceSystemPE.IntegrationTests.Infraestructura;

/// <summary>Comprueba la configuración de registros HTTP de clientes con rutas sensibles.</summary>
[TestFixture]
public sealed class RegistrosHttpTests
{
    /// <summary>Los clientes sensibles no usan los manejadores de log predeterminados.</summary>
    [Test]
    public void Clientes_sensibles_no_registran_las_url_por_defecto()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddInfrastructureServices(new ConfigurationBuilder().Build());
        services.AddHttpClient("control");
        using var provider = services.BuildServiceProvider();
        var factory = provider.GetRequiredService<IHttpMessageHandlerFactory>();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(TieneRegistroHttp(factory.CreateHandler("control")), Is.True);
            Assert.That(TieneRegistroHttp(factory.CreateHandler(nameof(ClienteCulqi))), Is.False);
            var izipay = factory.CreateHandler(nameof(ClienteSesionIzipay));
            Assert.That(TieneRegistroHttp(izipay), Is.False);
            Assert.That(PermiteRedireccion(izipay), Is.False);
            Assert.That(TieneRegistroHttp(factory.CreateHandler(nameof(ClienteTarjetasCulqi))), Is.False);
            Assert.That(TieneRegistroHttp(factory.CreateHandler(nameof(IConsultaDocumentos))), Is.False);
            Assert.That(TieneRegistroHttp(factory.CreateHandler(nameof(IEnvioWebhooks))), Is.False);
        }
    }

    private static bool PermiteRedireccion(HttpMessageHandler handler)
    {
        while (handler is DelegatingHandler delegating)
        {
            handler = delegating.InnerHandler;
        }

        return handler is not HttpClientHandler cliente || cliente.AllowAutoRedirect;
    }

    private static bool TieneRegistroHttp(HttpMessageHandler handler)
    {
        while (handler is not null)
        {
            if (handler.GetType().Name.Contains("Logging", StringComparison.Ordinal))
            {
                return true;
            }

            handler = (handler as DelegatingHandler)?.InnerHandler;
        }

        return false;
    }
}