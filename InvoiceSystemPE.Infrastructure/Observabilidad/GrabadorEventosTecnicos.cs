using InvoiceSystemPE.Common.Observabilidad;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace InvoiceSystemPE.Infrastructure.Observabilidad;

/// <summary>
/// Guarda en lotes los eventos técnicos encolados. Si la base no responde, descarta el lote (lo cuenta en la métrica y
/// deja una línea en el log con el tipo del error) y sigue: nunca reintenta en bucle ni detiene el proceso.
/// </summary>
public sealed class GrabadorEventosTecnicos(ColaEventosTecnicos cola, OpcionesObservabilidad opciones, IServiceScopeFactory alcances, ILogger<GrabadorEventosTecnicos> logger) : BackgroundService
{
    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var lote = new List<EventoTecnico>(opciones.TamanoLote);
        try
        {
            while (await cola.Lector.WaitToReadAsync(stoppingToken))
            {
                while (lote.Count < opciones.TamanoLote && cola.Lector.TryRead(out var evento))
                {
                    lote.Add(evento);
                }

                await GuardarAsync(lote, stoppingToken);
                lote.Clear();
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Al cerrar, lo que quedó en la cola se pierde: es telemetría de mejor esfuerzo.
        }
    }

    /// <summary>
    /// Guarda un lote en un alcance propio; ante cualquier error lo descarta.
    /// </summary>
    /// <param name="lote">Eventos a guardar.</param>
    /// <param name="cancellationToken">Cancela la escritura.</param>
    /// <returns>Una tarea que representa la operación asíncrona.</returns>
    private async Task GuardarAsync(List<EventoTecnico> lote, CancellationToken cancellationToken)
    {
        if (lote.Count == 0)
        {
            return;
        }

        try
        {
            using var alcance = alcances.CreateScope();
            var db = alcance.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Set<EventoTecnico>().AddRange(lote);
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            TelemetriaSistema.EventosTecnicosDescartados.Add(lote.Count);
            // La excepción de almacenamiento puede contener datos sensibles.
#pragma warning disable S6667
            logger.LogWarning("No se pudieron guardar {Cantidad} evento(s) técnico(s) ({Tipo}); se descartan.", lote.Count, ex.GetType().Name);
#pragma warning restore S6667
        }
    }
}