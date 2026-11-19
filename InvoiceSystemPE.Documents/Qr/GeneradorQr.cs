using InvoiceSystemPE.Domain.Interfaces;

using QRCoder;

namespace InvoiceSystemPE.Documents.Qr;

/// <inheritdoc />
public sealed class GeneradorQr : IGeneradorQr
{
    /// <summary>Píxeles por módulo: suficiente para verse nítido en pantallas de alta densidad.</summary>
    private const int PixelesPorModulo = 8;

    /// <inheritdoc />
    public byte[] GenerarPng(string contenido)
    {
        ArgumentException.ThrowIfNullOrEmpty(contenido);
        using var datos = QRCodeGenerator.GenerateQrCode(contenido, QRCodeGenerator.ECCLevel.M);

        return new PngByteQRCode(datos).GetGraphic(PixelesPorModulo);
    }
}