using InvoiceSystemPE.Domain.Correo;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Infrastructure.Correo;

/// <summary>Arma el mensaje con su plantilla y lo entrega por el medio configurado.</summary>
public sealed class ServicioCorreo(IPlantillasCorreo plantillas, IEnvioCorreo envio) : IServicioCorreo
{
    /// <inheritdoc />
    public bool Disponible => envio.Disponible;

    /// <inheritdoc />
    public Task EnviarAsync(MensajeCorreo mensaje, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mensaje);
        return envio.EnviarAsync(plantillas.Armar(mensaje), cancellationToken);
    }
}