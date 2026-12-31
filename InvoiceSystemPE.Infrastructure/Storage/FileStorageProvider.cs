namespace InvoiceSystemPE.Infrastructure.Storage;

/// <summary>Dónde se guardan los archivos de la aplicación.</summary>
public enum FileStorageProvider
{
    /// <summary>Una carpeta del disco: desarrollo o un servidor propio con disco persistente.</summary>
    Local = 0,

    /// <summary>Azure Blob Storage, con la identidad administrada de la aplicación (sin claves).</summary>
    Blob = 1
}