namespace InvoiceSystemPE.Domain.Validacion;

/// <summary>
/// Validación del formato del RUC peruano (no consulta si existe en SUNAT).
/// </summary>
public static class Ruc
{

    /// <summary>
    /// Almacena el estado asociado a Pesos.
    /// </summary>
    private static readonly int[] Pesos = [5, 4, 3, 2, 7, 6, 5, 4, 3, 2];

    /// <summary>
    /// Almacena el estado asociado a Prefijos.
    /// </summary>
    private static readonly string[] Prefijos = ["10", "15", "16", "17", "20"];

    /// <summary>
    /// 11 dígitos, prefijo válido (10, 15, 16, 17 o 20) y dígito verificador correcto.
    /// </summary>
    /// <param name="ruc">Valor de entrada 'ruc'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static bool EsValido(string ruc)
    {
        if (ruc is not { Length: 11 } || !ruc.All(char.IsAsciiDigit) || !Prefijos.Contains(ruc[..2]))
        {
            return false;
        }

        var suma = Pesos.Select((peso, i) => peso * (ruc[i] - '0')).Sum();
        var verificador = (11 - (suma % 11)) % 10;

        return verificador == ruc[10] - '0';
    }
}