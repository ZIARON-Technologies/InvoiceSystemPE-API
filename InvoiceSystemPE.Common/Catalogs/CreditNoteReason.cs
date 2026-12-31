namespace InvoiceSystemPE.Common.Catalogs;

/// <summary>
/// Catálogo 09: tipo (motivo) de nota de crédito.
/// </summary>
public static class CreditNoteReason
{

    /// <summary>
    /// Define el valor constante Catalogo.
    /// </summary>
    public const string Catalog = "09";

    /// <summary>
    /// Define el valor constante OperationVoiding.
    /// </summary>
    public const string OperationVoiding = "01";

    /// <summary>
    /// Define el valor constante RucErrorVoiding.
    /// </summary>
    public const string RucErrorVoiding = "02";

    /// <summary>
    /// Define el valor constante DescriptionCorrection.
    /// </summary>
    public const string DescriptionCorrection = "03";

    /// <summary>
    /// Define el valor constante GlobalDiscount.
    /// </summary>
    public const string GlobalDiscount = "04";

    /// <summary>
    /// Define el valor constante DiscountByItem.
    /// </summary>
    public const string DiscountByItem = "05";

    /// <summary>
    /// Define el valor constante TotalRefund.
    /// </summary>
    public const string TotalRefund = "06";

    /// <summary>
    /// Define el valor constante RefundByItem.
    /// </summary>
    public const string RefundByItem = "07";

    /// <summary>
    /// Define el valor constante Bonificacion.
    /// </summary>
    public const string Bonus = "08";

    /// <summary>
    /// Define el valor constante ValueDecrease.
    /// </summary>
    public const string ValueDecrease = "09";

    /// <summary>
    /// Define el valor constante OthersConcepts.
    /// </summary>
    public const string OthersConcepts = "10";

    /// <summary>
    /// Define el valor constante PaymentDateAmountAdjustment.
    /// </summary>
    public const string PaymentDateAmountAdjustment = "13";

    /// <summary>
    /// Indica si el motivo deja sin efecto el comprobante completo: anulación de la operación, anulación por error en el RUC o
    /// devolución total.
    /// </summary>
    /// <param name="reason">Código del catálogo 09.</param>
    /// <returns><c>true</c> si la nota anula el comprobante por completo.</returns>
    public static bool VoidsFully(string reason)
    {
        return reason is OperationVoiding or RucErrorVoiding or TotalRefund;
    }
}