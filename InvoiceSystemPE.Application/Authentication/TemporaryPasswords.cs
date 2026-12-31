using System.Security.Cryptography;

namespace InvoiceSystemPE.Application.Authentication;

/// <summary>
/// Contraseñas temporales para usuarios que crea un administrador (se muestran una sola vez).
/// </summary>
public static class TemporaryPasswords
{
    // Sin caracteres que se confunden al dictarlos o copiarlos a mano (0/O, 1/l/I).
    /// <summary>
    /// Define el valor constante Letras.
    /// </summary>
    private const string Letters = "abcdefghjkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ";

    /// <summary>
    /// Define el valor constante Numeros.
    /// </summary>
    private const string Numbers = "23456789";

    /// <summary>
    /// 12 caracteres con letras y números (cumple las reglas de contraseña).
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    public static string Generate()
    {
        var characters = new char[12];
        for (var i = 0; i < characters.Length; i++)
        {
            var source = i % 4 == 3 ? Numbers : Letters;
            characters[i] = source[RandomNumberGenerator.GetInt32(source.Length)];
        }

        RandomNumberGenerator.Shuffle(characters.AsSpan());

        return new string(characters);
    }
}