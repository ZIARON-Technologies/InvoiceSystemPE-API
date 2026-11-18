using System.Security.Cryptography;

namespace InvoiceSystemPE.Application.Autenticacion;

/// <summary>
/// Contraseñas temporales para usuarios que crea un administrador (se muestran una sola vez).
/// </summary>
public static class ClavesTemporales
{
    // Sin caracteres que se confunden al dictarlos o copiarlos a mano (0/O, 1/l/I).
    /// <summary>
    /// Define el valor constante Letras.
    /// </summary>
    private const string Letras = "abcdefghjkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ";

    /// <summary>
    /// Define el valor constante Numeros.
    /// </summary>
    private const string Numeros = "23456789";

    /// <summary>
    /// 12 caracteres con letras y números (cumple las reglas de contraseña).
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    public static string Generar()
    {
        var caracteres = new char[12];
        for (var i = 0; i < caracteres.Length; i++)
        {
            var origen = i % 4 == 3 ? Numeros : Letras;
            caracteres[i] = origen[RandomNumberGenerator.GetInt32(origen.Length)];
        }

        RandomNumberGenerator.Shuffle(caracteres.AsSpan());

        return new string(caracteres);
    }
}