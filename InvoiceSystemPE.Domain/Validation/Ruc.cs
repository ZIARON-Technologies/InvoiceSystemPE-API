namespace InvoiceSystemPE.Domain.Validation;

/// <summary>
/// Validación del formato del RUC peruano (no consulta si existe en SUNAT).
/// </summary>
public static class Ruc
{

    /// <summary>
    /// Almacena el estado asociado a Pesos.
    /// </summary>
    private static readonly int[] Weights = [5, 4, 3, 2, 7, 6, 5, 4, 3, 2];

    /// <summary>
    /// Almacena el estado asociado a Prefijos.
    /// </summary>
    private static readonly string[] Prefixes = ["10", "15", "16", "17", "20"];

    /// <summary>
    /// 11 dígitos, prefijo válido (10, 15, 16, 17 o 20) y dígito verificador correcto.
    /// </summary>
    /// <param name="ruc">Valor de entrada 'ruc'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static bool IsValid(string ruc)
    {
        if (ruc is not { Length: 11 } || !ruc.All(char.IsAsciiDigit) || !Prefixes.Contains(ruc[..2]))
        {
            return false;
        }

        var sum = Weights.Select((weight, i) => weight * (ruc[i] - '0')).Sum();
        var checker = (11 - (sum % 11)) % 10;

        return checker == ruc[10] - '0';
    }
}