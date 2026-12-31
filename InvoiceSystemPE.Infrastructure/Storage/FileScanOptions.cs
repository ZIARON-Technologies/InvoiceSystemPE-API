namespace InvoiceSystemPE.Infrastructure.Storage;

/// <summary>Configuración del servicio de análisis de archivos.</summary>
public sealed class FileScanOptions
{
    /// <summary>Sección de configuración.</summary>
    public const string Section = "Payments:Transfer:FileScan";

    /// <summary>Indica si se consulta el servicio de análisis.</summary>
    public bool Enabled { get; set; }

    /// <summary>Nombre o dirección del servidor clamd privado.</summary>
    public string Server { get; set; }

    /// <summary>Puerto TCP del servidor clamd.</summary>
    public int Port { get; set; }

    /// <summary>Tiempo máximo de análisis en segundos.</summary>
    public int WaitSeconds { get; set; }
}