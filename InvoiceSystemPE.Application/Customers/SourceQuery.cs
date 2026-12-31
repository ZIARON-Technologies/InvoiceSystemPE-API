namespace InvoiceSystemPE.Application.Customers;

/// <summary>
/// De dónde salieron los datos de una consulta de documento.
/// </summary>
public enum SourceQuery
{
    /// <summary>
    /// Cliente ya registrado en la empresa (por ejemplo, de una venta anterior).
    /// </summary>
    Customer = 1,

    /// <summary>
    /// Padrón de SUNAT (RUC).
    /// </summary>
    Sunat,

    /// <summary>
    /// RENIEC (DNI).
    /// </summary>
    Reniec
}