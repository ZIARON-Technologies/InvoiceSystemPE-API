namespace InvoiceSystemPE.Application.Comprobantes;

/// <summary>
/// Parámetros de la emisión que dependen de la norma vigente (sección <c>Emision</c> de appsettings). No van fijos en
/// el código porque cambian por ley o por fecha (dudas B1 y B3 de <c>docs/PENDIENTES.md</c>).
/// </summary>
public sealed class OpcionesEmision
{
    /// <summary>
    /// Nombre de la sección en la configuración.
    /// </summary>
    public const string Seccion = "Emision";

    /// <summary>
    /// Esperas por defecto entre reintentos, en minutos.
    /// </summary>
    public static readonly IReadOnlyList<int> EsperasPorDefecto = [1, 2, 5, 10, 30, 60];

    /// <summary>
    /// Tasa del IGV en porcentaje (18 = 16% IGV + 2% IPM).
    /// </summary>
    public decimal PorcentajeIgv { get; set; } = 18m;

    /// <summary>
    /// Impuesto a las bolsas plásticas por bolsa: S/ 0.50 desde 2023 (Ley 30884).
    /// </summary>
    public decimal IcbperPorBolsa { get; set; } = 0.50m;

    /// <summary>
    /// Monto desde el que la boleta debe identificar al cliente (Reglamento de Comprobantes de Pago).
    /// </summary>
    public decimal MontoBoletaRequiereCliente { get; set; } = 700m;

    /// <summary>
    /// Días hacia atrás que puede tener la fecha de emisión. SUNAT recibe la factura y sus notas hasta el tercer día
    /// calendario siguiente a la emisión (R. S. 000003-2023/SUNAT, vigente desde el 06/01/2023). Se aplica igual a la
    /// boleta para no arriesgar un rechazo por presentación fuera de plazo (ERR-2108). Duda B8 de
    /// <c>docs/PENDIENTES.md</c>: confirmar el plazo de la boleta para 2027.
    /// </summary>
    public int DiasAtrasoMaximo { get; set; } = 3;

    /// <summary>
    /// Máximo de ítems por comprobante.
    /// </summary>
    public int MaximoItems { get; set; } = 500;

    /// <summary>
    /// Reintentos automáticos de un envío con error temporal antes de dejarlo para reenvío manual.
    /// </summary>
    public int IntentosMaximos { get; set; } = 10;

    /// <summary>
    /// Minutos de espera antes de cada reintento (el último valor se repite). Crecen para no insistir mientras SUNAT
    /// está caído. Si no se configura, se usa <see cref="EsperasPorDefecto"/>: 1, 2, 5, 10, 30 y luego cada 60 minutos.
    /// (Sin valor inicial a propósito: el enlazador de configuración agrega a los arreglos en vez de reemplazarlos.)
    /// </summary>
    public int[] MinutosEntreIntentos { get; set; }

    /// <summary>
    /// Comprobantes que el Worker envía en cada vuelta.
    /// </summary>
    public int LoteWorker { get; set; } = 20;

    /// <summary>Espera antes del reintento número <paramref name="intento"/> (1 = primer reintento).</summary>
    /// <param name="intento">Valor de entrada 'intento'.</param>
    /// <returns>El resultado de la operación.</returns>
    public TimeSpan EsperaAntesDe(int intento)
    {
        IReadOnlyList<int> lista = MinutosEntreIntentos is { Length: > 0 } configurados ? configurados : EsperasPorDefecto;
        var minutos = lista[Math.Clamp(intento - 1, 0, lista.Count - 1)];

        return TimeSpan.FromMinutes(Math.Max(1, minutos));
    }
}