namespace InvoiceSystemPE.Common.Catalogs;

/// <summary>Un catálogo del Anexo N.° 8 de SUNAT (por ejemplo el 07: tipo de afectación del IGV).</summary>
public sealed record CatalogoSunat(string Numero, string Nombre, IReadOnlyList<CatalogoSunatItem> Items);

/// <summary>Un código de un catálogo SUNAT.</summary>
/// <param name="Extras">Columnas adicionales del catálogo (p. ej. "Codigo de tributo" en el 07).</param>
/// <param name="VigenteDesde">Si tiene valor, el código recién es válido desde esa fecha.</param>
/// <param name="VigenteHasta">Si tiene valor, el código deja de ser válido después de esa fecha.</param>
public sealed record CatalogoSunatItem(
    string Codigo,
    string Descripcion,
    IReadOnlyDictionary<string, string> Extras,
    DateOnly? VigenteDesde = null,
    DateOnly? VigenteHasta = null)
{
    public bool EstaVigente(DateOnly fecha) =>
        (VigenteDesde is null || fecha >= VigenteDesde) && (VigenteHasta is null || fecha <= VigenteHasta);
}