namespace InvoiceSystemPE.Common.Enums;

/// <summary>
/// Ambiente al que da acceso una API key.
/// </summary>
public enum ApiKeyEnvironment : byte
{
    /// <summary>
    /// Pruebas: la API key emite contra el ambiente beta de SUNAT.
    /// </summary>
    Test = 1,
    /// <summary>
    /// Producción: la API key emite comprobantes con valor legal.
    /// </summary>
    Production = 2
}