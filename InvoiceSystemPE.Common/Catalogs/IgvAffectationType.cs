namespace InvoiceSystemPE.Common.Catalogs;

/// <summary>
/// Catálogo 07: tipo de afectación del IGV.
/// </summary>
public static class IgvAffectationType
{

    /// <summary>
    /// Define el valor constante Catalogo.
    /// </summary>
    public const string Catalog = "07";

    /// <summary>
    /// Define el valor constante Gravado.
    /// </summary>
    public const string Taxable = "10";

    /// <summary>
    /// Define el valor constante IvapTaxable.
    /// </summary>
    public const string IvapTaxable = "17";

    /// <summary>
    /// Define el valor constante Exonerado.
    /// </summary>
    public const string Exempt = "20";

    /// <summary>
    /// Define el valor constante FreeExempt.
    /// </summary>
    public const string FreeExempt = "21";

    /// <summary>
    /// Define el valor constante Inafecto.
    /// </summary>
    public const string Nontaxable = "30";

    /// <summary>
    /// Define el valor constante FreeNontaxable.
    /// </summary>
    public const string FreeNontaxable = "37";

    /// <summary>
    /// Define el valor constante Exportacion.
    /// </summary>
    public const string Export = "40";

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="code">Valor de entrada 'code'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static bool IsTaxable(string code)
    {
        return code.Length == 2 && code[0] == '1';
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="code">Valor de entrada 'code'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static bool IsExempt(string code)
    {
        return code.Length == 2 && code[0] == '2';
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="code">Valor de entrada 'code'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static bool IsNontaxable(string code)
    {
        return code.Length == 2 && code[0] == '3';
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="code">Valor de entrada 'code'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static bool IsExport(string code)
    {
        return code == Export;
    }

    /// <summary>
    /// Operación onerosa (se cobra): 10, 17, 20, 30 y 40. El resto son gratuitas.
    /// </summary>
    /// <param name="code">Valor de entrada 'code'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static bool IsOnerous(string code)
    {
        return code is Taxable or IvapTaxable or Exempt or Nontaxable or Export;
    }

    /// <summary>
    /// Retiros, bonificaciones y transferencias gratuitas: 11–16, 21 y 31–37.
    /// </summary>
    /// <param name="code">Valor de entrada 'code'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static bool IsFree(string code)
    {
        return code is
        "11" or "12" or "13" or "14" or "15" or "16" or "21" or "31" or "32" or "33" or "34" or "35" or "36" or "37";
    }

    /// <summary>
    /// Tributo que corresponde a la afectación en una operación onerosa.
    /// </summary>
    /// <param name="code">Valor de entrada 'code'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static string OnerousTax(string code)
    {
        return code switch
        {
            Taxable => Tax.Igv,
            IvapTaxable => Tax.Ivap,
            Exempt => Tax.Exempt,
            Nontaxable => Tax.Nontaxable,
            Export => Tax.Export,
            _ => Tax.Free,
        };
    }
}