namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Desde dónde llega la solicitud actual (IP y navegador), para la auditoría y los avisos de seguridad. Fuera de una
/// solicitud web (Worker, línea de comandos) ambos valores son <see langword="null"/>.
/// </summary>
public interface IClienteActual
{
    /// <summary>IP del cliente.</summary>
    string Ip { get; }

    /// <summary>Agente del navegador (User-Agent).</summary>
    string Navegador { get; }
}