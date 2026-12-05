using InvoiceSystemPE.Application.Comprobantes;
using InvoiceSystemPE.Application.Lotes;
using InvoiceSystemPE.Common.Observabilidad;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using System.Diagnostics;

namespace InvoiceSystemPE.Worker.Jobs;

/// <summary>
/// Envía a SUNAT los comprobantes pendientes y reintenta los que tuvieron un error temporal, con espera creciente
/// (<see cref="OpcionesEmision.MinutosEntreIntentos"/>). Recorre todas las empresas.
/// <para>
/// Cada comprobante se envía en su propio alcance de inyección de dependencias (su propio contexto de datos): si
/// uno falla o choca con la API, no afecta a los demás. La API y el Worker nunca envían el mismo comprobante a la
/// vez: <see cref="IEnvioComprobantes"/> lo "toma" con control de concurrencia antes de enviarlo.
/// </para>
/// En la Etapa 3 también consultará los tickets del resumen diario y de las comunicaciones de baja.
/// </summary>
public class SunatDispatchJob(IServiceScopeFactory scopes, OpcionesEmision opciones, TimeProvider reloj, IRegistroEventosTecnicos eventos, ILogger<SunatDispatchJob> logger) : BackgroundService
{

    /// <summary>
    /// Almacena el estado asociado a Intervalo.
    /// </summary>
    private static readonly TimeSpan Intervalo = TimeSpan.FromSeconds(30);

    /// <inheritdoc />
    /// <param name="stoppingToken">Valor de entrada 'stoppingToken'.</param>
    /// <returns>El resultado de la operación.</returns>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("SunatDispatchJob iniciado (cada {Intervalo}).", Intervalo);
        }

        using var timer = new PeriodicTimer(Intervalo);
        do
        {
            using var ciclo = CicloTrabajo.Iniciar("sunat");
            var inicio = Stopwatch.GetTimestamp();
            try
            {
                await ProcesarAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                ciclo.Fallo(eventos, ex);
                // Un error inesperado (por ejemplo, la base de datos caída) no detiene el proceso: se reintenta en la siguiente vuelta.
                logger.LogError(ex, "SunatDispatchJob: error al procesar los envíos pendientes.");
            }
            finally
            {
                TelemetriaSistema.DuracionCicloSunat.Record(Stopwatch.GetElapsedTime(inicio).TotalMilliseconds);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    /// <summary>
    /// Una vuelta: busca los comprobantes por enviar y los envía uno por uno.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task ProcesarAsync(CancellationToken cancellationToken)
    {
        List<Guid> pendientes;
        using (var scope = CrearAlcance())
        {
            var repositorio = scope.ServiceProvider.GetRequiredService<IRepositorioComprobantes>();
            pendientes = await repositorio.ListarPorEnviarAsync(reloj.GetUtcNow().UtcDateTime, Math.Max(1, opciones.LoteWorker), cancellationToken);
        }

        if (pendientes.Count > 0)
        {
            if (logger.IsEnabled(LogLevel.Information))
            {
                logger.LogInformation("SunatDispatchJob: {Cantidad} comprobante(s) por enviar.", pendientes.Count);
            }
            foreach (var idPublico in pendientes)
            {
                using var scope = CrearAlcance();
                try
                {
                    await scope.ServiceProvider.GetRequiredService<IEnvioComprobantes>().EnviarAsync(idPublico, cancellationToken: cancellationToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogError(ex, "SunatDispatchJob: no se pudo enviar el comprobante {Comprobante}.", idPublico);
                }
            }
        }

        // RA y RC devuelven ticket; el mismo proceso los envía y consulta hasta que SUNAT resuelva el lote.
        using var alcanceLotes = CrearAlcance();
        await alcanceLotes.ServiceProvider.GetRequiredService<IProcesadorLotesSunat>().ProcesarPendientesAsync(cancellationToken);
    }

    /// <summary>
    /// Alcance nuevo sin filtro de empresa: el Worker trabaja con todas.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    private IServiceScope CrearAlcance()
    {
        var scope = scopes.CreateScope();
        scope.ServiceProvider.GetRequiredService<EmpresaActual>().QuitarFiltro();

        return scope;
    }
}