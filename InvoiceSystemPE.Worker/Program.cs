using InvoiceSystemPE.Application.Documents;
using InvoiceSystemPE.Application.ServiceCollection;
using InvoiceSystemPE.Documents.ServiceCollection;
using InvoiceSystemPE.Infrastructure.Observability;
using InvoiceSystemPE.Infrastructure.Security;
using InvoiceSystemPE.Infrastructure.ServiceCollection;
using InvoiceSystemPE.Sunat.ServiceCollection;
using InvoiceSystemPE.Worker.Jobs;

namespace InvoiceSystemPE.Worker;

/// <summary>
/// Punto de entrada del Worker: procesos en segundo plano (envíos a SUNAT, reintentos, avisos, webhooks).
/// </summary>
public static class Program
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="args">Valor de entrada 'args'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static async Task Main(string[] args)
    {
        var builder = Host.CreateApplicationBuilder(args);

        // Mismas llaves y nombre de aplicación que la API (sección DataProtection): comparten Data Protection.
        builder.Services.AddDataProtectionKeys(builder.Configuration, builder.Environment);

        builder.Services
            .AddApplicationServices()
            .AddInfrastructureServices(builder.Configuration)
            .AddSunatServices(builder.Configuration)
            .AddDocumentServices();

        // Exportación OpenTelemetry (sección "OpenTelemetry", apagada por defecto): ciclos de trabajos, HTTP saliente y SQL.
        builder.Services.ExportableTelemetryAdd(builder.Configuration, "InvoiceSystemPE.Worker");

        // Mismos parámetros de emisión que la API (sección "Emision"): reintentos y tamaño de lote.
        builder.Services.AddSingleton(builder.Configuration.GetSection(IssuanceOptions.Section).Get<IssuanceOptions>() ?? new IssuanceOptions());

        // Procesos en segundo plano (ver Jobs/)
        builder.Services.AddHostedService<SunatDispatchJob>();
        builder.Services.AddHostedService<EmailAlertsJob>();
        builder.Services.AddHostedService<WebhooksJob>();
        builder.Services.AddHostedService<DespatchAdviceJob>();
        builder.Services.AddHostedService<TestRenewalsJob>();
        builder.Services.AddHostedService<CouponReservationJob>();

        var host = builder.Build();
        await host.RunAsync();
    }
}