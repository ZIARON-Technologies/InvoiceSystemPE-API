using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.UnitTests.TestDoubles;

/// <summary>QR de mentira: las pruebas solo comprueban que se entrega una imagen.</summary>
internal sealed class FakeQr : IQrGenerator
{
    /// <summary>Genera el QR del contenido como PNG (negro sobre blanco, con margen para que lo lea cualquier cámara).</summary>
    /// <param name="content">Texto a codificar.</param>
    /// <returns>Los bytes del PNG.</returns>
    public byte[] GeneratePng(string content) => [0x89, 0x50, 0x4E, 0x47];
}