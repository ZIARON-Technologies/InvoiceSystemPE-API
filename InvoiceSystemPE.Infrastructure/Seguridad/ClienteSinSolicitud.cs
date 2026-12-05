using InvoiceSystemPE.Domain.Interfaces;
using System.Diagnostics;

namespace InvoiceSystemPE.Infrastructure.Seguridad;

/// <summary>Cliente de los procesos sin solicitud web (Worker, línea de comandos): sin IP, navegador ni usuario.</summary>
public sealed class ClienteSinSolicitud : IClienteActual
{
    /// <inheritdoc />
    public string Ip => null;

    /// <inheritdoc />
    public string Navegador => null;

    /// <inheritdoc />
    public string Correlacion => Activity.Current?.TraceId.ToHexString();
}