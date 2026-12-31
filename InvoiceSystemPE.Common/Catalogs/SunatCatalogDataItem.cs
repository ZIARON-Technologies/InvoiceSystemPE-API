namespace InvoiceSystemPE.Common.Catalogs;

/// <summary>
/// Un código de un catálogo SUNAT.
/// </summary>
/// <param name="Extras">Columnas adicionales del catálogo (p. ej. "Codigo de tributo" en el 07).</param>
/// <param name="ValidFrom">Si tiene valor, el código recién es válido desde esa fecha.</param>
/// <param name="ValidUntil">Si tiene valor, el código deja de ser válido después de esa fecha.</param>
/// <param name="Description">Descripción oficial.</param>
/// <param name="Code">Código del catálogo.</param>
public sealed record SunatCatalogDataItem(
    string Code,
    string Description,
    IReadOnlyDictionary<string, string> Extras,
    DateOnly? ValidFrom = null,
    DateOnly? ValidUntil = null)
{
    /// <summary>
    /// Indica si el código está vigente en la fecha indicada.
    /// </summary>
    /// <param name="date">Valor de entrada 'date'.</param>
    /// <returns>El resultado de la operación.</returns>
    public bool IsCurrent(DateOnly date)
    {
        return (ValidFrom is null || date >= ValidFrom) && (ValidUntil is null || date <= ValidUntil);
    }
}