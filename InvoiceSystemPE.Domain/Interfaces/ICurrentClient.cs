namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Desde dónde llega la solicitud actual (IP y navegador), para la auditoría y los avisos de seguridad. Fuera de una
/// solicitud web (Worker, línea de comandos) ambos valores son <see langword="null"/>.
/// </summary>
public interface ICurrentClient
{
    /// <summary>IP del cliente.</summary>
    string Ip { get; }

    /// <summary>Agente del navegador (User-Agent).</summary>
    string Browser { get; }

    /// <summary>Identificador de seguimiento de la solicitud o del ciclo actual (el mismo que se muestra en un error 500).</summary>
    string Correlation => null;

    /// <summary>Usuario autenticado según el token (nunca según datos enviados por el cliente).</summary>
    Guid? UserPublicId => null;
}