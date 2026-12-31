namespace InvoiceSystemPE.Domain.Models;

/// <summary>Resultado del análisis de un archivo recibido.</summary>
public enum FileScanResult
{
    /// <summary>El analizador informó que no detectó amenazas.</summary>
    WithoutDetections,

    /// <summary>El analizador detectó una amenaza.</summary>
    DetectedThreat,

    /// <summary>No fue posible obtener un resultado confiable.</summary>
    NotAvailable
}