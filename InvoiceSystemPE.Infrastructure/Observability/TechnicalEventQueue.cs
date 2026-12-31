using InvoiceSystemPE.Common.Observability;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using System.Threading.Channels;

namespace InvoiceSystemPE.Infrastructure.Observability;

/// <summary>
/// Cola acotada en memoria: registrar un evento nunca bloquea ni falla. Si la cola está llena (pico de errores o base
/// caída), el evento se descarta y se cuenta en la métrica <c>invoicesystem.eventos-tecnicos.descartados</c>. Al cerrar
/// el proceso se pierden los que no alcanzaron a guardarse: es telemetría de mejor esfuerzo, no auditoría.
/// </summary>
public sealed class TechnicalEventQueue : ITechnicalEventLog, ITechnicalEventReader
{
    private readonly Channel<TechnicalEvent> _channel;
    private readonly bool _enabled;

    /// <summary>
    /// Crea la cola con la capacidad configurada.
    /// </summary>
    /// <param name="options">Opciones de observabilidad.</param>
    public TechnicalEventQueue(ObservabilityOptions options)
    {
        _enabled = options.RegisterEvents;
        _channel = Channel.CreateBounded<TechnicalEvent>(new BoundedChannelOptions(options.QueueCapacity)
        {
            // Con Wait, TryWrite no espera: devuelve false si está llena y así se puede contar el descarte.
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
            SingleWriter = false
        });
    }

    /// <summary>Lector de la cola, para el proceso que guarda los eventos.</summary>
    public ChannelReader<TechnicalEvent> Reader => _channel.Reader;

    /// <summary>Encola el evento para guardarlo.</summary>
    /// <param name="eventItem">Evento a guardar.</param>
    /// <returns><see langword="true"/> si se encoló; <see langword="false"/> si se descartó por falta de espacio.</returns>
    public bool Register(TechnicalEvent eventItem)
    {
        if (!_enabled || eventItem is null)
        {
            return false;
        }

        if (!_channel.Writer.TryWrite(eventItem))
        {
            SystemTelemetry.DiscardedTechnicalEvents.Add(1);
            return false;
        }

        return true;
    }
}