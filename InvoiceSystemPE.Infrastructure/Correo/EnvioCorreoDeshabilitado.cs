using Microsoft.Extensions.Logging;

namespace InvoiceSystemPE.Infrastructure.Correo;

/// <summary>Sin proveedor: no entrega nada y no registra destinatarios, enlaces ni códigos.</summary>
public sealed class EnvioCorreoDeshabilitado(ILogger<EnvioCorreoDeshabilitado> logger) : IEnvioCorreo
{
    /// <inheritdoc />
    public bool Disponible => false;

    /// <inheritdoc />
    public Task EnviarAsync(CorreoSaliente correo, CancellationToken cancellationToken = default)
    {
        logger.LogWarning("No se entregó un correo ({Plantilla}) porque no hay proveedor configurado.", correo.Plantilla);
        return Task.CompletedTask;
    }
}