namespace InvoiceSystemPE.Domain.Sunat;

/// <summary>
/// XML ya firmado, listo para comprimir y enviar.
/// </summary>
/// <param name="FileName">Nombre sin extensión: <c>RUC-TT-SERIE-NUMERO</c> (por ejemplo <c>20123456789-01-F001-1</c>).</param>
/// <param name="Xml">Contenido del XML en UTF-8, sin BOM.</param>
/// <param name="Hash">
/// Valor del resumen de la firma (<c>ds:DigestValue</c>, en Base64). Es el "código hash" que va en la
/// representación impresa y en el código QR.
/// </param>
public sealed record SignedDocument(string FileName, byte[] Xml, string Hash);