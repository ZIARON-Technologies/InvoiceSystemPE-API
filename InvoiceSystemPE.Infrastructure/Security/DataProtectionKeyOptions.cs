namespace InvoiceSystemPE.Infrastructure.Security;

/// <summary>
/// Sección <c>DataProtection</c>: dónde se guardan las llaves de Data Protection (protegen los datos sensibles cifrados
/// por la aplicación). La API y el Worker deben compartir las mismas llaves y el mismo nombre de aplicación; si las llaves
/// se pierden (reinicio de un contenedor, varias instancias), lo cifrado deja de poder leerse.
/// </summary>
public sealed class DataProtectionKeyOptions
{
    /// <summary>Nombre de la sección en la configuración.</summary>
    public const string Section = "DataProtection";

    /// <summary>Nombre de aplicación común a la API y al Worker (aísla sus llaves de otras aplicaciones).</summary>
    public string ApplicationName { get; init; } = "InvoiceSystemPE";

    /// <summary>Carpeta local de las llaves (fuera del repositorio). Para un servidor propio o Development.</summary>
    public string KeyFolder { get; init; } = "";

    /// <summary>URL del blob donde se guardan las llaves (Azure Storage, con identidad administrada).</summary>
    public string KeysBlobUrl { get; init; } = "";

    /// <summary>URL de la llave de Key Vault que cifra las llaves guardadas en el blob.</summary>
    public string KeyVaultKeyUrl { get; init; } = "";
}