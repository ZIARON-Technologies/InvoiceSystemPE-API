using InvoiceSystemPE.Domain.Correo;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Entrega mensajes transaccionales con su plantilla. La implementación nunca registra tokens, códigos, claves ni el
/// contenido del mensaje. Mientras no haya proveedor, <see cref="Disponible"/> es <see langword="false"/> y los
/// flujos que dependen del correo no generan ni guardan nada.
/// </summary>
public interface IServicioCorreo
{
    /// <summary>Indica si existe un medio configurado para entregar mensajes.</summary>
    bool Disponible { get; }

    /// <summary>Arma el mensaje con su plantilla y lo entrega.</summary>
    /// <param name="mensaje">Mensaje a enviar; su tipo decide la plantilla.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Una tarea que termina al entregar el mensaje al medio de envío.</returns>
    Task EnviarAsync(MensajeCorreo mensaje, CancellationToken cancellationToken = default);
}