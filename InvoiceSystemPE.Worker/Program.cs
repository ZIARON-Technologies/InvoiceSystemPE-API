using InvoiceSystemPE.Application.Comprobantes;
using InvoiceSystemPE.Application.ServiceCollection;
using InvoiceSystemPE.Documents.ServiceCollection;
using InvoiceSystemPE.Infrastructure.ServiceCollection;
using InvoiceSystemPE.Sunat.ServiceCollection;
using InvoiceSystemPE.Worker.Jobs;

using Microsoft.AspNetCore.DataProtection;

namespace InvoiceSystemPE.Worker
{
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

            // Mismo nombre de aplicación que la API: comparten las llaves de Data Protection (protector de datos sensibles).
            builder.Services.AddDataProtection().SetApplicationName("InvoiceSystemPE");

            builder.Services
                .AddApplicationServices()
                .AddInfrastructureServices(builder.Configuration)
                .AddSunatServices(builder.Configuration)
                .AddDocumentServices();

            // Mismos parámetros de emisión que la API (sección "Emision"): reintentos y tamaño de lote.
            builder.Services.AddSingleton(builder.Configuration.GetSection(OpcionesEmision.Seccion).Get<OpcionesEmision>() ?? new OpcionesEmision());

            // Procesos en segundo plano (ver Jobs/)
            builder.Services.AddHostedService<SunatDispatchJob>();
            builder.Services.AddHostedService<AlertasCorreoJob>();
            builder.Services.AddHostedService<DemosVencidasJob>();

            var host = builder.Build();
            await host.RunAsync();
        }
    }
}