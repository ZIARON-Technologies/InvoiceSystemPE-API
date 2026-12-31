using InvoiceSystemPE.Domain.Email;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Entrega mensajes transaccionales con su plantilla. La implementación nunca registra tokens, códigos, claves ni el
/// contenido del mensaje. Mientras no haya proveedor, <see cref="Available"/> es <see langword="false"/> y los
/// flujos que dependen del correo no generan ni guardan nada.
/// </summary>
public interface IEmailService
{
    /// <summary>Indica si existe un medio configurado para entregar mensajes.</summary>
    bool Available { get; }

    /// <summary>Arma el mensaje con su plantilla y lo entrega.</summary>
    /// <param name="message">Mensaje a enviar; su tipo decide la plantilla.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Una tarea que termina al entregar el mensaje al medio de envío.</returns>
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}