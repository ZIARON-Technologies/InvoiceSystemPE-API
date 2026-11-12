using InvoiceSystemPE.Application.Comprobantes;
using InvoiceSystemPE.Application.ServiceCollection;
using InvoiceSystemPE.Documents.ServiceCollection;
using InvoiceSystemPE.Infrastructure.ServiceCollection;
using InvoiceSystemPE.Sunat.ServiceCollection;
using InvoiceSystemPE.Worker.Jobs;

namespace InvoiceSystemPE.Worker
{
    public static class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = Host.CreateApplicationBuilder(args);

            builder.Services
                .AddApplicationServices()
                .AddInfrastructureServices(builder.Configuration)
                .AddSunatServices(builder.Configuration)
                .AddDocumentServices();

            // Mismos parámetros de emisión que la API (sección "Emision"): reintentos y tamaño de lote.
            builder.Services.AddSingleton(builder.Configuration.GetSection(OpcionesEmision.Seccion).Get<OpcionesEmision>() ?? new OpcionesEmision());

            // Procesos en segundo plano (ver Jobs/)
            builder.Services.AddHostedService<SunatDispatchJob>();

            var host = builder.Build();
            await host.RunAsync();
        }
    }
}