using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Registro de eventos técnicos en segundo plano: no bloquea la solicitud ni falla si la base no responde. La
/// durabilidad es de mejor esfuerzo: si la cola está llena o la base cae, el evento se descarta (queda la métrica y el
/// registro del log).
/// </summary>
public interface IRegistroEventosTecnicos
{
    /// <summary>Encola el evento para guardarlo.</summary>
    /// <param name="evento">Evento a guardar.</param>
    /// <returns><see langword="true"/> si se encoló; <see langword="false"/> si se descartó por falta de espacio.</returns>
    bool Registrar(EventoTecnico evento);
}