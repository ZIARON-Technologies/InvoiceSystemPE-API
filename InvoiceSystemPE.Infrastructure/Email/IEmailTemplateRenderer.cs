using InvoiceSystemPE.Domain.Email;

namespace InvoiceSystemPE.Infrastructure.Email;

/// <summary>Contrato para armar cada correo (asunto, HTML, texto y adjuntos) a partir de su mensaje.</summary>
public interface IEmailTemplateRenderer
{
    /// <summary>Arma el correo listo para enviar.</summary>
    /// <param name="message">Mensaje con sus datos.</param>
    /// <param name="texts">Textos del área de correos en el idioma del destinatario; si es null, en español.</param>
    /// <returns>Asunto, HTML, texto y adjuntos.</returns>
    OutgoingEmail Build(EmailMessage message, IReadOnlyDictionary<string, string> texts = null);
}