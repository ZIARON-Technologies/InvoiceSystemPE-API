using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Catalogs;
using System.Globalization;

namespace InvoiceSystemPE.Domain.Calculation;

/// <summary>
/// Leyenda 1000 del comprobante: el importe total en letras ("CIENTO DIECIOCHO CON 00/100 SOLES").
/// </summary>
public static class AmountInWords
{

    /// <summary>
    /// Almacena el estado asociado a Unidades.
    /// </summary>
    private static readonly string[] Units =
        [
            "", "UNO", "DOS", "TRES", "CUATRO", "CINCO", "SEIS", "SIETE", "OCHO", "NUEVE", "DIEZ",
        "ONCE", "DOCE", "TRECE", "CATORCE", "QUINCE", "DIECISÉIS", "DIECISIETE", "DIECIOCHO", "DIECINUEVE", "VEINTE",
        "VEINTIUNO", "VEINTIDÓS", "VEINTITRÉS", "VEINTICUATRO", "VEINTICINCO", "VEINTISÉIS", "VEINTISIETE", "VEINTIOCHO", "VEINTINUEVE"
        ];

    /// <summary>
    /// Almacena el estado asociado a Decenas.
    /// </summary>
    private static readonly string[] Tens =
        ["", "", "", "TREINTA", "CUARENTA", "CINCUENTA", "SESENTA", "SETENTA", "OCHENTA", "NOVENTA"];

    /// <summary>
    /// Almacena el estado asociado a Centenas.
    /// </summary>
    private static readonly string[] Hundreds =
    [
        "", "CIENTO", "DOSCIENTOS", "TRESCIENTOS", "CUATROCIENTOS", "QUINIENTOS",
        "SEISCIENTOS", "SETECIENTOS", "OCHOCIENTOS", "NOVECIENTOS"
    ];

    /// <param name="amount">Importe total, de 0 a 999 999 999 999.99.</param>
    /// <param name="currency">Código ISO 4217: PEN, USD o EUR.</param>
    /// <returns>El resultado de la operación.</returns>
    public static string Convert(decimal amount, string currency)
    {
        if (amount is < 0m or >= 1_000_000_000_000m)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), AppResponseMessages.DomainFailures.AmountOutOfRange);
        }

        var rounded = Math.Round(amount, 2, MidpointRounding.AwayFromZero);
        var integer = (long)Math.Truncate(rounded);
        var cents = (int)((rounded - integer) * 100m);

        var letters = integer == 0 ? "CERO" : Integer(integer);

        return $"{letters} CON {cents.ToString("00", CultureInfo.InvariantCulture)}/100 {CurrencyName(currency)}";
    }

    /// <summary>
    /// Siempre en plural, como es habitual en los comprobantes peruanos ("UNO CON 00/100 SOLES").
    /// </summary>
    /// <param name="currency">Valor de entrada 'currency'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static string CurrencyName(string currency)
    {
        return currency switch
        {
            Currency.Soles => "SOLES",
            Currency.Dollars => "DÓLARES AMERICANOS",
            Currency.Euros => "EUROS",
            _ => throw new ArgumentException(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.TechnicalTemplates.Message006, (object)(currency)), nameof(currency))
        };
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="number">Valor de entrada 'number'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static string Integer(long number)
    {
        var parts = new List<string>();

        var millions = number / 1_000_000;
        var miles = number % 1_000_000 / 1_000;
        var rest = (int)(number % 1_000);

        if (millions > 0)
        {
            // "UN MILLÓN", "DOS MILLONES", "MIL MILLONES", "DOS MIL QUINIENTOS MILLONES"
            parts.Add(millions == 1 ? "UN MILLÓN" : $"{Miles(millions)} MILLONES");
        }

        if (miles > 0)
        {
            parts.Add(miles == 1 ? "MIL" : $"{Apocopate(Hundred((int)miles))} MIL");
        }

        if (rest > 0)
        {
            parts.Add(Hundred(rest));
        }

        return string.Join(' ', parts);
    }

    /// <summary>
    /// Números de 1 a 999 999 delante de "MILLONES" (con apócope: "VEINTIÚN", "UN").
    /// </summary>
    /// <param name="number">Valor de entrada 'number'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static string Miles(long number)
    {
        var miles = (int)(number / 1_000);
        var rest = (int)(number % 1_000);
        var parts = new List<string>();

        if (miles > 0)
        {
            parts.Add(miles == 1 ? "MIL" : $"{Apocopate(Hundred(miles))} MIL");
        }

        if (rest > 0)
        {
            parts.Add(Apocopate(Hundred(rest)));
        }

        return string.Join(' ', parts);
    }

    /// <summary>
    /// Números de 1 a 999.
    /// </summary>
    /// <param name="number">Valor de entrada 'number'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static string Hundred(int number)
    {
        if (number == 100)
        {
            return "CIEN";
        }

        var hundred = Hundreds[number / 100];
        var rest = number % 100;
        var unit = rest % 10 > 0 ? $" Y {Units[rest % 10]}" : "";
        var ten = rest < 30 ? Units[rest] : Tens[rest / 10] + unit;

        if (hundred.Length == 0)
        {
            return ten;
        }

        if (ten.Length == 0)
        {
            return hundred;
        }

        return $"{hundred} {ten}";
    }

    /// <summary>
    /// "UNO" pasa a "UN" delante de MIL o MILLONES: "VEINTIÚN MIL", "TREINTA Y UN MIL".
    /// </summary>
    /// <param name="letters">Valor de entrada 'letters'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static string Apocopate(string letters)
    {
        if (letters.EndsWith("VEINTIUNO", StringComparison.Ordinal))
        {
            return letters[..^"VEINTIUNO".Length] + "VEINTIÚN";
        }

        if (letters.EndsWith("UNO", StringComparison.Ordinal))
        {
            return letters[..^1];
        }

        return letters;
    }
}