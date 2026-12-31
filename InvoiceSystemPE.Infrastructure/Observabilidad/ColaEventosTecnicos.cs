using InvoiceSystemPE.Common.Observabilidad;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using System.Threading.Channels;

namespace InvoiceSystemPE.Infrastructure.Observabilidad;

/// <summary>
/// Cola acotada en memoria: registrar un evento nunca bloquea ni falla. Si la cola está llena (pico de errores o base
/// caída), el evento se descarta y se cuenta en la métrica <c>invoicesystem.eventos-tecnicos.descartados</c>. Al cerrar
/// el proceso se pierden los que no alcanzaron a guardarse: es telemetría de mejor esfuerzo, no auditoría.
/// </summary>
public sealed class ColaEventosTecnicos : IRegistroEventosTecnicos, ILectorEventosTecnicos
{
    private readonly Channel<EventoTecnico> _canal;
    private readonly bool _habilitada;

    /// <summary>
    /// Crea la cola con la capacidad configurada.
    /// </summary>
    /// <param name="opciones">Opciones de observabilidad.</param>
    public ColaEventosTecnicos(OpcionesObservabilidad opciones)
    {
        _habilitada = opciones.RegistrarEventos;
        _canal = Channel.CreateBounded<EventoTecnico>(new BoundedChannelOptions(opciones.CapacidadCola)
        {
            // Con Wait, TryWrite no espera: devuelve false si está llena y así se puede contar el descarte.
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
            SingleWriter = false
        });
    }

    /// <summary>Lector de la cola, para el proceso que guarda los eventos.</summary>
    public ChannelReader<EventoTecnico> Lector => _canal.Reader;

    /// <inheritdoc />
    public bool Registrar(EventoTecnico evento)
    {
        if (!_habilitada || evento is null)
        {
            return false;
        }

        if (!_canal.Writer.TryWrite(evento))
        {
            TelemetriaSistema.EventosTecnicosDescartados.Add(1);
            return false;
        }

        return true;
    }
}