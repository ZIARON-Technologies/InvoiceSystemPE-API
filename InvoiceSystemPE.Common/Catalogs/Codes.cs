namespace InvoiceSystemPE.Common.Catalogs;

// Constantes de los códigos SUNAT de los que depende la lógica (el cálculo necesita saber qué significa
// cada código). La lista completa, las descripciones y las vigencias están en las tablas maestras
// (ISunatCatalogRepository); las pruebas verifican que cada constante exista en el catálogo oficial.

/// <summary>
/// Catálogo 01: tipo de documento.
/// </summary>
public static class DocumentType
{

    /// <summary>
    /// Define el valor constante Catalogo.
    /// </summary>
    public const string Catalog = "01";

    /// <summary>
    /// Define el valor constante Factura.
    /// </summary>
    public const string Invoice = "01";

    /// <summary>
    /// Define el valor constante Boleta.
    /// </summary>
    public const string Receipt = "03";

    /// <summary>
    /// Define el valor constante CreditNote.
    /// </summary>
    public const string CreditNote = "07";

    /// <summary>
    /// Define el valor constante DebitNote.
    /// </summary>
    public const string DebitNote = "08";

    /// <summary>
    /// Guía de remisión remitente electrónica (serie T###).
    /// </summary>
    public const string SenderDespatchAdvice = "09";

    /// <summary>
    /// Guía de remisión transportista electrónica (serie V###).
    /// </summary>
    public const string CarrierDespatchAdvice = "31";

    /// <summary>
    /// Tipos que emite el MVP.
    /// </summary>
    public static readonly IReadOnlyList<string> Issuable = [Invoice, Receipt, CreditNote, DebitNote];

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="code">Valor de entrada 'code'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static bool IsNote(string code)
    {
        return code is CreditNote or DebitNote;
    }
}