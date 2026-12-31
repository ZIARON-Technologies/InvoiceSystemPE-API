namespace InvoiceSystemPE.Infrastructure.Secrets;

/// <summary>
/// Sección <c>KeyVault</c>: bóveda de Azure Key Vault para los secretos de las empresas.
/// </summary>
public sealed class KeyVaultOptions
{

    /// <summary>
    /// Define el valor constante Seccion.
    /// </summary>
    public const string Section = "KeyVault";

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Uri { get; set; }
}