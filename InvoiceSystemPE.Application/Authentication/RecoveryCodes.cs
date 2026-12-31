using System.Security.Cryptography;
using System.Text;

namespace InvoiceSystemPE.Application.Authentication;

/// <summary>
/// Códigos de recuperación MFA: diez caracteres de un alfabeto sin letras confundibles (unos 50 bits), mostrados
/// como <c>ABCDE-FGHJK</c>. Solo se persiste su hash SHA-256 normalizado; el valor se entrega una única vez.
/// </summary>
public static class RecoveryCodes
{
    // Sin 0/O, 1/I/L: se leen y se dictan sin confusión.
    private const string Alphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";
    private const int Length = 10;

    /// <summary>Genera la cantidad indicada de códigos distintos.</summary>
    public static IReadOnlyList<string> Generate(int quantity)
    {
        var codes = new HashSet<string>();
        while (codes.Count < quantity)
        {
            var characters = new char[Length];
            for (var i = 0; i < Length; i++)
            {
                characters[i] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];
            }

            codes.Add($"{new string(characters, 0, Length / 2)}-{new string(characters, Length / 2, Length / 2)}");
        }

        return [.. codes];
    }

    /// <summary>Hash que se guarda: ignora mayúsculas, espacios y guiones que el usuario escriba.</summary>
    public static string Hash(string code)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(Normalize(code))));
    }

    /// <summary>Indica si el texto tiene la forma de un código de recuperación (y no de un TOTP de seis dígitos).</summary>
    public static bool HasFormat(string code)
    {
        var normalized = Normalize(code);
        return normalized.Length == Length && normalized.All(c => Alphabet.Contains(c));
    }

    private static string Normalize(string code)
    {
        return new string([.. (code ?? string.Empty).Where(c => !char.IsWhiteSpace(c) && c != '-').Select(char.ToUpperInvariant)]);
    }
}