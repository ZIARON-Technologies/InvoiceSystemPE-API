using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Catalogs;
using System.Globalization;

namespace InvoiceSystemPE.Domain.Calculo;

/// <summary>
/// Leyenda 1000 del comprobante: el importe total en letras ("CIENTO DIECIOCHO CON 00/100 SOLES").
/// </summary>
public static class MontoEnLetras
{

    /// <summary>
    /// Almacena el estado asociado a Unidades.
    /// </summary>
    private static readonly string[] Unidades =
        [
            "", "UNO", "DOS", "TRES", "CUATRO", "CINCO", "SEIS", "SIETE", "OCHO", "NUEVE", "DIEZ",
        "ONCE", "DOCE", "TRECE", "CATORCE", "QUINCE", "DIECISÉIS", "DIECISIETE", "DIECIOCHO", "DIECINUEVE", "VEINTE",
        "VEINTIUNO", "VEINTIDÓS", "VEINTITRÉS", "VEINTICUATRO", "VEINTICINCO", "VEINTISÉIS", "VEINTISIETE", "VEINTIOCHO", "VEINTINUEVE"
        ];

    /// <summary>
    /// Almacena el estado asociado a Decenas.
    /// </summary>
    private static readonly string[] Decenas =
        ["", "", "", "TREINTA", "CUARENTA", "CINCUENTA", "SESENTA", "SETENTA", "OCHENTA", "NOVENTA"];

    /// <summary>
    /// Almacena el estado asociado a Centenas.
    /// </summary>
    private static readonly string[] Centenas =
    [
        "", "CIENTO", "DOSCIENTOS", "TRESCIENTOS", "CUATROCIENTOS", "QUINIENTOS",
        "SEISCIENTOS", "SETECIENTOS", "OCHOCIENTOS", "NOVECIENTOS"
    ];

    /// <param name="importe">Importe total, de 0 a 999 999 999 999.99.</param>
    /// <param name="moneda">Código ISO 4217: PEN, USD o EUR.</param>
    /// <returns>El resultado de la operación.</returns>
    public static string Convertir(decimal importe, string moneda)
    {
        if (importe is < 0m or >= 1_000_000_000_000m)
        {
            throw new ArgumentOutOfRangeException(nameof(importe), AppResponseMessages.DomainFailures.AmountOutOfRange);
        }

        var redondeado = Math.Round(importe, 2, MidpointRounding.AwayFromZero);
        var entero = (long)Math.Truncate(redondeado);
        var centimos = (int)((redondeado - entero) * 100m);

        var letras = entero == 0 ? "CERO" : Entero(entero);

        return $"{letras} CON {centimos.ToString("00", CultureInfo.InvariantCulture)}/100 {NombreMoneda(moneda)}";
    }

    /// <summary>
    /// Siempre en plural, como es habitual en los comprobantes peruanos ("UNO CON 00/100 SOLES").
    /// </summary>
    /// <param name="moneda">Valor de entrada 'moneda'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static string NombreMoneda(string moneda)
    {
        return moneda switch
        {
            Moneda.Soles => "SOLES",
            Moneda.Dolares => "DÓLARES AMERICANOS",
            Moneda.Euros => "EUROS",
            _ => throw new ArgumentException(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.TechnicalTemplates.Message006, (object)(moneda)), nameof(moneda))
        };
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="numero">Valor de entrada 'numero'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static string Entero(long numero)
    {
        var partes = new List<string>();

        var millones = numero / 1_000_000;
        var miles = numero % 1_000_000 / 1_000;
        var resto = (int)(numero % 1_000);

        if (millones > 0)
        {
            // "UN MILLÓN", "DOS MILLONES", "MIL MILLONES", "DOS MIL QUINIENTOS MILLONES"
            partes.Add(millones == 1 ? "UN MILLÓN" : $"{Miles(millones)} MILLONES");
        }

        if (miles > 0)
        {
            partes.Add(miles == 1 ? "MIL" : $"{Apocopar(Centena((int)miles))} MIL");
        }

        if (resto > 0)
        {
            partes.Add(Centena(resto));
        }

        return string.Join(' ', partes);
    }

    /// <summary>
    /// Números de 1 a 999 999 delante de "MILLONES" (con apócope: "VEINTIÚN", "UN").
    /// </summary>
    /// <param name="numero">Valor de entrada 'numero'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static string Miles(long numero)
    {
        var miles = (int)(numero / 1_000);
        var resto = (int)(numero % 1_000);
        var partes = new List<string>();

        if (miles > 0)
        {
            partes.Add(miles == 1 ? "MIL" : $"{Apocopar(Centena(miles))} MIL");
        }

        if (resto > 0)
        {
            partes.Add(Apocopar(Centena(resto)));
        }

        return string.Join(' ', partes);
    }

    /// <summary>
    /// Números de 1 a 999.
    /// </summary>
    /// <param name="numero">Valor de entrada 'numero'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static string Centena(int numero)
    {
        if (numero == 100)
        {
            return "CIEN";
        }

        var centena = Centenas[numero / 100];
        var resto = numero % 100;
        var unidad = resto % 10 > 0 ? $" Y {Unidades[resto % 10]}" : "";
        var decena = resto < 30 ? Unidades[resto] : Decenas[resto / 10] + unidad;

        if (centena.Length == 0)
        {
            return decena;
        }

        if (decena.Length == 0)
        {
            return centena;
        }

        return $"{centena} {decena}";
    }

    /// <summary>
    /// "UNO" pasa a "UN" delante de MIL o MILLONES: "VEINTIÚN MIL", "TREINTA Y UN MIL".
    /// </summary>
    /// <param name="letras">Valor de entrada 'letras'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static string Apocopar(string letras)
    {
        if (letras.EndsWith("VEINTIUNO", StringComparison.Ordinal))
        {
            return letras[..^"VEINTIUNO".Length] + "VEINTIÚN";
        }

        if (letras.EndsWith("UNO", StringComparison.Ordinal))
        {
            return letras[..^1];
        }

        return letras;
    }
}