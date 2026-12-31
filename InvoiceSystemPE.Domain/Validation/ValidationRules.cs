namespace InvoiceSystemPE.Domain.Validation;

/// <summary>
/// Límites que dependen de la norma vigente y pueden cambiar; no van fijos en la lógica.
/// </summary>
/// <param name="ReceiptAmountRequiresCustomer">
/// Importe a partir del cual la boleta debe identificar al cliente con documento y nombre
/// (Reglamento de Comprobantes de Pago). Monto por confirmar: duda B2 de <c>docs/PENDIENTES.md</c>.
/// </param>
/// <param name="AllowedIgvRates">Tasas del IGV que acepta SUNAT (ERR-3291), en porcentaje.</param>
public sealed record ValidationRules(decimal ReceiptAmountRequiresCustomer = 700m, IReadOnlyList<decimal> AllowedIgvRates = null)
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public IReadOnlyList<decimal> IgvRates { get; } = AllowedIgvRates ?? [18m, 10.5m];
}