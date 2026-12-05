using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Worker.Jobs;

/// <summary>Ejecuta renovaciones exclusivamente de prueba cuando se habilita expresamente.</summary>
public sealed class RenovacionesPruebaJob(IServiceScopeFactory scopes, OpcionesRenovacionAutomatica opciones, IRegistroEventosTecnicos eventos, ILogger<RenovacionesPruebaJob> logger) : BackgroundService
{
    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!opciones.Habilitado)
        {
            return;
        }

        if (opciones.IntervaloSegundos is < 5 or > 86400 || opciones.AnticipacionHoras is < 1 or > 744 || opciones.TamanoLote is < 1 or > 100)
        {
            logger.LogError("La configuración del proceso de renovación de prueba no es válida.");
            return;
        }

        var cursor = 0L;
        using var temporizador = new PeriodicTimer(TimeSpan.FromSeconds(opciones.IntervaloSegundos));
        do
        {
            using var ciclo = CicloTrabajo.Iniciar("renovaciones");
            try
            {
                using var alcance = scopes.CreateScope();
                var resultado = await alcance.ServiceProvider.GetRequiredService<ProcesadorRenovacionesService>().ProcesarLoteAsync(cursor, stoppingToken);
                cursor = resultado.Cursor;
                if (resultado.Evaluadas > 0 && logger.IsEnabled(LogLevel.Information))
                {
                    logger.LogInformation("Renovaciones de prueba: {Evaluadas} evaluadas, {Verificadas} verificadas, {Pendientes} pendientes y {Errores} errores.", resultado.Evaluadas, resultado.Verificadas, resultado.Pendientes, resultado.Errores);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                ciclo.Fallo(eventos, ex);
                // No se registran excepciones que puedan contener referencias de pago o datos personales.
#pragma warning disable S6667
                logger.LogError("No se pudo completar el recorrido de renovaciones de prueba.");
#pragma warning restore S6667
            }
        }
        while (await temporizador.WaitForNextTickAsync(stoppingToken));
    }
}