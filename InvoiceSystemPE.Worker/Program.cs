using InvoiceSystemPE.Application.ServiceCollection;
using InvoiceSystemPE.Documents.ServiceCollection;
using InvoiceSystemPE.Infrastructure.ServiceCollection;
using InvoiceSystemPE.Sunat.ServiceCollection;
using InvoiceSystemPE.Worker.Jobs;

var builder = Host.CreateApplicationBuilder(args);

builder.Services
    .AddApplicationServices()
    .AddInfrastructureServices(builder.Configuration)
    .AddSunatServices()
    .AddDocumentServices();

// Procesos en segundo plano (ver Jobs/)
builder.Services.AddHostedService<SunatDispatchJob>();

var host = builder.Build();
await host.RunAsync();