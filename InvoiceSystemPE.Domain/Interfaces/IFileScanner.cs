using InvoiceSystemPE.Domain.Models;
namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Analiza contenido antes de aceptarlo como evidencia privada.</summary>
public interface IFileScanner
{
    /// <summary>Indica si el analizador tiene una configuración válida; no garantiza conectividad.</summary>
    bool IsConfigured();

    /// <summary>Analiza los bytes sin exponerlos en registros ni rutas públicas.</summary>
    Task<FileScanResult> ScanAsync(byte[] content, CancellationToken cancellationToken = default);
}