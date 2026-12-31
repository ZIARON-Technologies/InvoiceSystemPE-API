namespace InvoiceSystemPE.Common.Catalogs;

/// <summary>
/// Catálogo 51: tipo de operación.
/// </summary>
public static class OperationType
{

    /// <summary>
    /// Define el valor constante Catalogo.
    /// </summary>
    public const string Catalog = "51";

    /// <summary>
    /// Define el valor constante InternalSale.
    /// </summary>
    public const string InternalSale = "0101";

    /// <summary>
    /// Define el valor constante WellExport.
    /// </summary>
    public const string WellExport = "0200";

    /// <summary>
    /// Define el valor constante DetractionSubject.
    /// </summary>
    public const string DetractionSubject = "1001";

    /// <summary>
    /// Define el valor constante PerceptionSubject.
    /// </summary>
    public const string PerceptionSubject = "2001";

    /// <summary>
    /// Exportación de servicios prestados íntegramente en el país.
    /// </summary>
    public const string ServiceExport = "0201";

    /// <summary>
    /// Tipos de operación de exportación que admite el sistema.
    /// </summary>
    /// <param name="code">Tipo de operación.</param>
    /// <returns>Verdadero si es exportación.</returns>
    public static bool IsExport(string code)
    {
        return code is WellExport or ServiceExport;
    }
}