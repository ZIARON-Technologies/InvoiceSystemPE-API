using InvoiceSystemPE.Domain.Interfaces;
using System.Diagnostics;

namespace InvoiceSystemPE.Infrastructure.Security;

/// <summary>Cliente de los procesos sin solicitud web (Worker, línea de comandos): sin IP, navegador ni usuario.</summary>
public sealed class CustomerWithoutRequest : ICurrentClient
{
    /// <summary>IP del cliente.</summary>
    public string Ip => null;

    /// <summary>Agente del navegador (User-Agent).</summary>
    public string Browser => null;

    /// <summary>
    /// Identificador de traza de la actividad en curso (fuera de una solicitud HTTP).
    /// </summary>
    public string Correlation => Activity.Current?.TraceId.ToHexString();
}