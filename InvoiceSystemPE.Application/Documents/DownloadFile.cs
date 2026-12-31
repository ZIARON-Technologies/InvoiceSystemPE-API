namespace InvoiceSystemPE.Application.Documents;

/// <summary>
/// Archivo para descargar.
/// </summary>
/// <param name="Name">Nombre con extensión.</param>
/// <param name="ContentType">Tipo MIME.</param>
/// <param name="Content">Bytes del archivo.</param>
public sealed record DownloadFile(string Name, string ContentType, byte[] Content);