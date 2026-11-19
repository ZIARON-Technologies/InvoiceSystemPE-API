using System.Security.Cryptography;
using System.Text;

namespace InvoiceSystemPE.Application.Autenticacion;

/// <summary>
/// Códigos de recuperación MFA: diez caracteres de un alfabeto sin letras confundibles (unos 50 bits), mostrados
/// como <c>ABCDE-FGHJK</c>. Solo se persiste su hash SHA-256 normalizado; el valor se entrega una única vez.
/// </summary>
public static class CodigosRecuperacion
{
    // Sin 0/O, 1/I/L: se leen y se dictan sin confusión.
    private const string Alfabeto = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";
    private const int Longitud = 10;

    /// <summary>Genera la cantidad indicada de códigos distintos.</summary>
    public static IReadOnlyList<string> Generar(int cantidad)
    {
        var codigos = new HashSet<string>();
        while (codigos.Count < cantidad)
        {
            var caracteres = new char[Longitud];
            for (var i = 0; i < Longitud; i++)
            {
                caracteres[i] = Alfabeto[RandomNumberGenerator.GetInt32(Alfabeto.Length)];
            }

            codigos.Add($"{new string(caracteres, 0, Longitud / 2)}-{new string(caracteres, Longitud / 2, Longitud / 2)}");
        }

        return [.. codigos];
    }

    /// <summary>Hash que se guarda: ignora mayúsculas, espacios y guiones que el usuario escriba.</summary>
    public static string Hash(string codigo)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(Normalizar(codigo))));
    }

    /// <summary>Indica si el texto tiene la forma de un código de recuperación (y no de un TOTP de seis dígitos).</summary>
    public static bool TieneFormato(string codigo)
    {
        var normalizado = Normalizar(codigo);
        return normalizado.Length == Longitud && normalizado.All(c => Alfabeto.Contains(c));
    }

    private static string Normalizar(string codigo)
    {
        return new string((codigo ?? string.Empty).Where(c => !char.IsWhiteSpace(c) && c != '-').Select(char.ToUpperInvariant).ToArray());
    }
}