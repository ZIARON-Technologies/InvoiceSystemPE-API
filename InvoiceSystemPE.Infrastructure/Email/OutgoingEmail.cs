using InvoiceSystemPE.Domain.Email;

namespace InvoiceSystemPE.Infrastructure.Email;

/// <summary>Correo ya armado con su plantilla, listo para el medio de envío.</summary>
/// <param name="Recipient">Correo de destino.</param>
/// <param name="Subject">Asunto.</param>
/// <param name="Html">Cuerpo HTML.</param>
/// <param name="Text">Cuerpo en texto plano (para clientes de correo que no muestran HTML).</param>
/// <param name="Attachments">Archivos adjuntos.</param>
/// <param name="Template">Nombre de la plantilla usada (solo para registros, sin datos del mensaje).</param>
public sealed record OutgoingEmail(string Recipient, string Subject, string Html, string Text, IReadOnlyList<EmailAttachment> Attachments, string Template);