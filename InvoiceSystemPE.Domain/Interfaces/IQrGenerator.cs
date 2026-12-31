namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Genera imágenes QR en el servidor (sin servicios externos: el contenido puede ser secreto, como la URI de la
/// verificación en dos pasos).
/// </summary>
public interface IQrGenerator
{
    /// <summary>Genera el QR del contenido como PNG (negro sobre blanco, con margen para que lo lea cualquier cámara).</summary>
    /// <param name="content">Texto a codificar.</param>
    /// <returns>Los bytes del PNG.</returns>
    byte[] GeneratePng(string content);
}