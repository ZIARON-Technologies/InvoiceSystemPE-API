namespace InvoiceSystemPE.Infrastructure.Storage;

/// <summary>Dónde se guardan los archivos de la aplicación.</summary>
public enum ProveedorAlmacenamiento
{
    /// <summary>Una carpeta del disco: desarrollo o un servidor propio con disco persistente.</summary>
    Local = 0,

    /// <summary>Azure Blob Storage, con la identidad administrada de la aplicación (sin claves).</summary>
    Blob = 1
}

/// <summary>Dónde se guardan los XML, CDR, PDF, logos y vouchers (sección <c>Almacenamiento</c>).</summary>
public sealed class OpcionesAlmacenamiento
{
    /// <summary>
    /// Nombre de la sección en la configuración.
    /// </summary>
    public const string Seccion = "Almacenamiento";

    /// <summary>Contenedor por defecto en Blob Storage.</summary>
    public const string ContenedorPorDefecto = "documentos";

    /// <summary>Medio de almacenamiento. Por defecto, la carpeta local.</summary>
    public ProveedorAlmacenamiento Proveedor { get; set; }

    /// <summary>
    /// Carpeta raíz. Si no se configura, es <c>%LOCALAPPDATA%/InvoiceSystemPE/archivos</c> (en Linux,
    /// <c>~/.local/share/InvoiceSystemPE/archivos</c>): fuera del repositorio y la misma para la API y el Worker.
    /// Fuera de Development hay que configurarla: un contenedor pierde su disco al reiniciarse.
    /// </summary>
    public string RutaLocal { get; set; }

    /// <summary>
    /// Dirección de la cuenta de Blob Storage (por ejemplo, <c>https://stzrnispdev.blob.core.windows.net</c>). No es
    /// secreta: la aplicación entra con su identidad administrada.
    /// </summary>
    public string UrlCuenta { get; set; }

    /// <summary>Contenedor de Blob Storage donde van los archivos.</summary>
    public string Contenedor { get; set; } = ContenedorPorDefecto;

    /// <summary>
    /// Carpeta efectiva, con el valor por defecto aplicado.
    /// </summary>
    public string RutaEfectiva
    {
        get
        {
            return string.IsNullOrWhiteSpace(RutaLocal)
        ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "InvoiceSystemPE", "archivos")
        : RutaLocal;
        }
    }
}