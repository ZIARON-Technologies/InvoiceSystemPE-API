namespace InvoiceSystemPE.Common.Catalogs;

/// <summary>
/// Catálogo 10: tipo (motivo) de nota de débito.
/// </summary>
public static class DebitNoteReason
{

    /// <summary>
    /// Define el valor constante Catalogo.
    /// </summary>
    public const string Catalog = "10";

    /// <summary>
    /// Define el valor constante LateInterest.
    /// </summary>
    public const string LateInterest = "01";

    /// <summary>
    /// Define el valor constante ValueIncrease.
    /// </summary>
    public const string ValueIncrease = "02";

    /// <summary>
    /// Define el valor constante OthersConceptsPenalties.
    /// </summary>
    public const string OthersConceptsPenalties = "03";

    /// <summary>
    /// Vigente desde el 01/01/2027; solo para operaciones inafectas.
    /// </summary>
    public const string Penalties = "13";
}