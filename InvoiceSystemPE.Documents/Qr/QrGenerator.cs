using InvoiceSystemPE.Domain.Interfaces;

using QRCoder;

namespace InvoiceSystemPE.Documents.Qr;

/// <summary>
/// Genera imágenes QR en el servidor (sin servicios externos: el contenido puede ser secreto, como la URI de la
/// verificación en dos pasos).
/// </summary>
public sealed class QrGenerator : IQrGenerator
{
    /// <summary>Píxeles por módulo: suficiente para verse nítido en pantallas de alta densidad.</summary>
    private const int PixelsByModule = 8;

    /// <summary>Genera el QR del contenido como PNG (negro sobre blanco, con margen para que lo lea cualquier cámara).</summary>
    /// <param name="content">Texto a codificar.</param>
    /// <returns>Los bytes del PNG.</returns>
    public byte[] GeneratePng(string content)
    {
        ArgumentException.ThrowIfNullOrEmpty(content);
        using var data = QRCodeGenerator.GenerateQrCode(content, QRCodeGenerator.ECCLevel.M);

        return new PngByteQRCode(data).GetGraphic(PixelsByModule);
    }
}