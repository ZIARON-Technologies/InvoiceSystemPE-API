using InvoiceSystemPE.Application.GuiasRemision;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

namespace InvoiceSystemPE.Worker.Jobs;

/// <summary>Reintenta GRE pendientes de todas las empresas mediante el servicio REST de SUNAT.</summary>
public sealed class GuiasRemisionJob(IServiceScopeFactory scopes, TimeProvider reloj, IRegistroEventosTecnicos eventos, ILogger<GuiasRemisionJob> logger) : BackgroundService
{
    private static readonly TimeSpan Intervalo = TimeSpan.FromSeconds(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var temporizador = new PeriodicTimer(Intervalo);
        do
        {
            using var ciclo = CicloTrabajo.Iniciar("gre");
            try
            {
                using var alcance = scopes.CreateScope();
                alcance.ServiceProvider.GetRequiredService<IControlEmpresaActual>().QuitarFiltro();
                var repositorio = alcance.ServiceProvider.GetRequiredService<IRepositorioGuiasRemision>();
                var pendientes = await repositorio.ListarPorEnviarAsync(reloj.GetUtcNow().UtcDateTime, 20, stoppingToken);
                foreach (var guia in pendientes)
                {
                    await alcance.ServiceProvider.GetRequiredService<IGuiasRemisionService>().EnviarAsync(guia, stoppingToken);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                ciclo.Fallo(eventos, ex);
                logger.LogError(ex, AppResponseMessages.TechnicalLogs.Message042);
            }
        }
        while (await temporizador.WaitForNextTickAsync(stoppingToken));
    }
}