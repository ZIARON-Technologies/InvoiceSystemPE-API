namespace InvoiceSystemPE.Infrastructure.Storage;

/// <summary>Dónde se guardan los XML, CDR, PDF, logos y vouchers (sección <c>Almacenamiento</c>).</summary>
public sealed class FileStorageOptions
{
    /// <summary>
    /// Nombre de la sección en la configuración.
    /// </summary>
    public const string Section = "Storage";

    /// <summary>Contenedor por defecto en Blob Storage.</summary>
    public const string ContainerByDefault = "documents";

    /// <summary>Medio de almacenamiento. Por defecto, la carpeta local.</summary>
    public FileStorageProvider Provider { get; set; }

    /// <summary>
    /// Carpeta raíz. Si no se configura, es <c>%LOCALAPPDATA%/InvoiceSystemPE/archivos</c> (en Linux,
    /// <c>~/.local/share/InvoiceSystemPE/archivos</c>): fuera del repositorio y la misma para la API y el Worker.
    /// Fuera de Development hay que configurarla: un contenedor pierde su disco al reiniciarse.
    /// </summary>
    public string LocalPath { get; set; }

    /// <summary>
    /// Dirección de la cuenta de Blob Storage (por ejemplo, <c>https://stzrnispdev.blob.core.windows.net</c>). No es
    /// secreta: la aplicación entra con su identidad administrada.
    /// </summary>
    public string AccountUrl { get; set; }

    /// <summary>Contenedor de Blob Storage donde van los archivos.</summary>
    public string Container { get; set; } = ContainerByDefault;

    /// <summary>
    /// Carpeta efectiva, con el valor por defecto aplicado.
    /// </summary>
    public string EffectivePath
    {
        get
        {
            return string.IsNullOrWhiteSpace(LocalPath)
        ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "InvoiceSystemPE", "files")
        : LocalPath;
        }
    }
}