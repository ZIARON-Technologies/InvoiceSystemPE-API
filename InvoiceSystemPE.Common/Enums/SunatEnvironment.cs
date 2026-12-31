namespace InvoiceSystemPE.Common.Enums;

/// <summary>
/// Ambiente de SUNAT contra el que emite la empresa.
/// </summary>
public enum SunatEnvironment : byte
{
    /// <summary>
    /// Pruebas: los comprobantes no tienen valor legal.
    /// </summary>
    Beta = 1,
    /// <summary>
    /// Producción: los comprobantes tienen valor legal.
    /// </summary>
    Production = 2
}