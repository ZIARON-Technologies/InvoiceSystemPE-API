using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.Payments;
using InvoiceSystemPE.Infrastructure.ServiceCollection;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace InvoiceSystemPE.IntegrationTests.Infrastructure;

/// <summary>Comprueba la configuración de registros HTTP de clientes con rutas sensibles.</summary>
[TestFixture]
public sealed class HttpLogsTests
{
    /// <summary>Los clientes sensibles no usan los manejadores de log predeterminados.</summary>
    [Test]
    public void Customers_sensitive_not_record_the_url_by_default()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddInfrastructureServices(new ConfigurationBuilder().Build());
        services.AddHttpClient("control");
        using var provider = services.BuildServiceProvider();
        var factory = provider.GetRequiredService<IHttpMessageHandlerFactory>();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(HasHttpRecord(factory.CreateHandler("control")), Is.True);
            Assert.That(HasHttpRecord(factory.CreateHandler(nameof(CulqiClient))), Is.False);
            var izipay = factory.CreateHandler(nameof(IzipaySessionClient));
            Assert.That(HasHttpRecord(izipay), Is.False);
            Assert.That(AllowsRedirect(izipay), Is.False);
            Assert.That(HasHttpRecord(factory.CreateHandler(nameof(CulqiCardClient))), Is.False);
            Assert.That(HasHttpRecord(factory.CreateHandler(nameof(IDocumentQuery))), Is.False);
            Assert.That(HasHttpRecord(factory.CreateHandler(nameof(IWebhookSender))), Is.False);
        }
    }

    private static bool AllowsRedirect(HttpMessageHandler handler)
    {
        while (handler is DelegatingHandler delegating)
        {
            handler = delegating.InnerHandler;
        }

        return handler is not HttpClientHandler client || client.AllowAutoRedirect;
    }

    private static bool HasHttpRecord(HttpMessageHandler handler)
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