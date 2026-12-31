namespace InvoiceSystemPE.Domain.Email;

/// <summary>Comprobante electrónico enviado al cliente, con el PDF y el XML adjuntos.</summary>
/// <param name="Recipient">Correo del cliente.</param>
/// <param name="Name">Nombre o razón social del cliente.</param>
/// <param name="Issuer">Razón social de la empresa que emite.</param>
/// <param name="IssuerRuc">RUC de la empresa que emite.</param>
/// <param name="DocumentType">Nombre del comprobante (por ejemplo, "Factura electrónica").</param>
/// <param name="SeriesNumber">Serie y número (por ejemplo, F001-00000122).</param>
/// <param name="IssueDate">Fecha de emisión.</param>
/// <param name="Currency">Código de moneda (PEN, USD).</param>
/// <param name="Total">Importe total.</param>
/// <param name="Attachments">Archivos adjuntos (PDF y XML).</param>
public sealed record DocumentEmail(
    string Recipient,
    string Name,
    string Issuer,
    string IssuerRuc,
    string DocumentType,
    string SeriesNumber,
    DateOnly IssueDate,
    string Currency,
    decimal Total,
    IReadOnlyList<EmailAttachment> Attachments) : EmailMessage(Recipient, Name);