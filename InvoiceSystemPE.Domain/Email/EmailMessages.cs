namespace InvoiceSystemPE.Domain.Email;

/// <summary>
/// Mensaje transaccional. Cada tipo concreto tiene su propia plantilla (asunto, versión HTML y versión de texto); la
/// infraestructura la elige por el tipo, así que agregar un mensaje nuevo no cambia <see cref="Interfaces.IEmailService"/>.
/// </summary>
/// <param name="Recipient">Correo de destino.</param>
/// <param name="Name">Nombre con el que se saluda.</param>
public abstract record EmailMessage(string Recipient, string Name)
{
    /// <summary>
    /// Idioma del destinatario (BCP 47). Si no se indica, el correo sale en español (<c>es-PE</c>).
    /// </summary>
    public string Language { get; init; }
}