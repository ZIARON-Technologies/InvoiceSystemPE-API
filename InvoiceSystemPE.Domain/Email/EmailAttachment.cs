namespace InvoiceSystemPE.Domain.Email;

/// <summary>Archivo adjunto.</summary>
/// <param name="FileName">Nombre con extensión.</param>
/// <param name="ContentType">Tipo MIME.</param>
/// <param name="Content">Bytes del archivo.</param>
public sealed record EmailAttachment(string FileName, string ContentType, byte[] Content);