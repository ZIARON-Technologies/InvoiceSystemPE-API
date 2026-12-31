namespace InvoiceSystemPE.Application.Documents;

/// <summary>
/// Parámetros de la emisión que dependen de la norma vigente (sección <c>Emision</c> de appsettings). No van fijos en
/// el código porque cambian por ley o por fecha (dudas B1 y B3 de <c>docs/PENDIENTES.md</c>).
/// </summary>
public sealed class IssuanceOptions
{
    /// <summary>
    /// Nombre de la sección en la configuración.
    /// </summary>
    public const string Section = "Issuance";

    /// <summary>
    /// Esperas por defecto entre reintentos, en minutos.
    /// </summary>
    public static readonly IReadOnlyList<int> WaitsByDefault = [1, 2, 5, 10, 30, 60];

    /// <summary>
    /// Tasa del IGV en porcentaje (18 = 16% IGV + 2% IPM).
    /// </summary>
    public decimal IgvPercentage { get; set; } = 18m;

    /// <summary>
    /// Impuesto a las bolsas plásticas por bolsa: S/ 0.50 desde 2023 (Ley 30884).
    /// </summary>
    public decimal IcbperPerBag { get; set; } = 0.50m;

    /// <summary>
    /// Monto desde el que la boleta debe identificar al cliente (Reglamento de Comprobantes de Pago).
    /// </summary>
    public decimal ReceiptAmountRequiresCustomer { get; set; } = 700m;

    /// <summary>
    /// Días hacia atrás que puede tener la fecha de emisión. SUNAT recibe la factura y sus notas hasta el tercer día
    /// calendario siguiente a la emisión (R. S. 000003-2023/SUNAT, vigente desde el 06/01/2023). Se aplica igual a la
    /// boleta para no arriesgar un rechazo por presentación fuera de plazo (ERR-2108). Duda B8 de
    /// <c>docs/PENDIENTES.md</c>: confirmar el plazo de la boleta para 2027.
    /// </summary>
    public int MaxDelayDays { get; set; } = 3;

    /// <summary>
    /// Máximo de ítems por comprobante.
    /// </summary>
    public int MaxItems { get; set; } = 500;

    /// <summary>
    /// Reintentos automáticos de un envío con error temporal antes de dejarlo para reenvío manual.
    /// </summary>
    public int MaxAttempts { get; set; } = 10;

    /// <summary>
    /// Minutos de espera antes de cada reintento (el último valor se repite). Crecen para no insistir mientras SUNAT
    /// está caído. Si no se configura, se usa <see cref="WaitsByDefault"/>: 1, 2, 5, 10, 30 y luego cada 60 minutos.
    /// (Sin valor inicial a propósito: el enlazador de configuración agrega a los arreglos en vez de reemplazarlos.)
    /// </summary>
    public int[] MinutesBetweenAttempts { get; set; }

    /// <summary>
    /// Comprobantes que el Worker envía en cada vuelta.
    /// </summary>
    public int WorkerBatch { get; set; } = 20;

    /// <summary>Espera antes del reintento número <paramref name="attempt"/> (1 = primer reintento).</summary>
    /// <param name="attempt">Valor de entrada 'attempt'.</param>
    /// <returns>El resultado de la operación.</returns>
    public TimeSpan WaitBeforeOf(int attempt)
    {
        IReadOnlyList<int> list = MinutesBetweenAttempts is { Length: > 0 } configuredItems ? configuredItems : WaitsByDefault;
        var minutes = list[Math.Clamp(attempt - 1, 0, list.Count - 1)];

        return TimeSpan.FromMinutes(Math.Max(1, minutes));
    }
}