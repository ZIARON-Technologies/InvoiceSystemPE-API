using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Infrastructure.Seguridad;

/// <summary>Cliente de los procesos sin solicitud web (Worker, línea de comandos): no hay IP ni navegador.</summary>
public sealed class ClienteSinSolicitud : IClienteActual
{
    /// <inheritdoc />
    public string Ip => null;

    /// <inheritdoc />
    public string Navegador => null;
}