using InvoiceSystemPE.Domain.Entities;
using System.Threading.Channels;

namespace InvoiceSystemPE.Infrastructure.Observability;

/// <summary>
/// Contrato de lectura de la cola de eventos técnicos: lo usa el proceso en segundo plano que los guarda en lotes.
/// Quien registra eventos usa <see cref="Domain.Interfaces.ITechnicalEventLog"/>.
/// </summary>
public interface ITechnicalEventReader
{
    /// <summary>Lector de la cola, para el proceso que guarda los eventos.</summary>
    ChannelReader<TechnicalEvent> Reader
    {
        get;
    }
}