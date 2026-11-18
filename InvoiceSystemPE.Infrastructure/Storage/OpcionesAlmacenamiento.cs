namespace InvoiceSystemPE.Infrastructure.Storage;

/// <summary>Dónde se guardan los XML y CDR (sección <c>Almacenamiento</c>).</summary>
public sealed class OpcionesAlmacenamiento
{
    /// <summary>
    /// Nombre de la sección en la configuración.
    /// </summary>
    public const string Seccion = "Almacenamiento";

    /// <summary>
    /// Carpeta raíz. Si no se configura, es <c>%LOCALAPPDATA%/InvoiceSystemPE/archivos</c> (en Linux,
    /// <c>~/.local/share/InvoiceSystemPE/archivos</c>): fuera del repositorio y la misma para la API y el Worker.
    /// </summary>
    public string RutaLocal { get; set; }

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