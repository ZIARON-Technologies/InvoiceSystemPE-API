namespace InvoiceSystemPE.Infrastructure.Email;

/// <summary>
/// Medio de envío (proveedor). Hoy: deshabilitado o carpeta local de desarrollo; el proveedor real (Etapa 7) se agrega
/// como otra implementación, sin tocar las plantillas ni la lógica.
/// </summary>
public interface IEmailSender
{
    /// <summary>Hay un medio configurado.</summary>
    bool Available { get; }

    /// <summary>Entrega el correo armado.</summary>
    /// <param name="email">Correo a entregar.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Una tarea que termina al entregarlo.</returns>
    Task SendAsync(OutgoingEmail email, CancellationToken cancellationToken = default);
}