namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Consulta eventos directamente en la pasarela configurada.</summary>
public interface IPasarelaEventos
{
    /// <summary>Recupera un evento autenticado con las credenciales del comercio.</summary>
    Task<EventoPasarela> ConsultarEventoAsync(string id, CancellationToken cancellationToken = default);
}