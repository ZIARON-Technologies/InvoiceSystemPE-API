using InvoiceSystemPE.Application.Comprobantes;
using InvoiceSystemPE.Application.ServiceCollection;
using InvoiceSystemPE.Documents.ServiceCollection;
using InvoiceSystemPE.Infrastructure.Observabilidad;
using InvoiceSystemPE.Infrastructure.Seguridad;
using InvoiceSystemPE.Infrastructure.ServiceCollection;
using InvoiceSystemPE.Sunat.ServiceCollection;
using InvoiceSystemPE.Worker.Jobs;

namespace InvoiceSystemPE.Worker;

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

        // Mismas llaves y nombre de aplicación que la API (sección ProteccionDatos): comparten Data Protection.
        builder.Services.AddProteccionDatos(builder.Configuration, builder.Environment);

        builder.Services
            .AddApplicationServices()
            .AddInfrastructureServices(builder.Configuration)
            .AddSunatServices(builder.Configuration)
            .AddDocumentServices();

        // Exportación OpenTelemetry (sección "OpenTelemetry", apagada por defecto): ciclos de trabajos, HTTP saliente y SQL.
        builder.Services.AddTelemetriaExportable(builder.Configuration, "InvoiceSystemPE.Worker");

        // Mismos parámetros de emisión que la API (sección "Emision"): reintentos y tamaño de lote.
        builder.Services.AddSingleton(builder.Configuration.GetSection(OpcionesEmision.Seccion).Get<OpcionesEmision>() ?? new OpcionesEmision());

        // Procesos en segundo plano (ver Jobs/)
        builder.Services.AddHostedService<SunatDispatchJob>();
        builder.Services.AddHostedService<AlertasCorreoJob>();
        builder.Services.AddHostedService<WebhooksJob>();
        builder.Services.AddHostedService<GuiasRemisionJob>();
        builder.Services.AddHostedService<RenovacionesPruebaJob>();
        builder.Services.AddHostedService<ReservasCuponJob>();

        var host = builder.Build();
        await host.RunAsync();
    }
}