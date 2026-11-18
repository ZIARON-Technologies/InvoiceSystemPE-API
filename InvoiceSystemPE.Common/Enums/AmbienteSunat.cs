namespace InvoiceSystemPE.Common.Enums;

/// <summary>
/// Ambiente de SUNAT contra el que emite la empresa.
/// </summary>
public enum AmbienteSunat : byte
{
    /// <summary>
    /// Pruebas: los comprobantes no tienen valor legal.
    /// </summary>
    Beta = 1,
    Produccion = 2
}