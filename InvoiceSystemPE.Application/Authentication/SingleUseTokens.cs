using System.Security.Cryptography;
using System.Text;

namespace InvoiceSystemPE.Application.Authentication;

/// <summary>Genera enlaces de un solo uso; la base de datos conserva solo su hash SHA-256.</summary>
public static class SingleUseTokens
{
    /// <summary>Genera 256 bits aleatorios codificados para URL.</summary>
    public static string Generate()
    {
        return Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    /// <summary>Calcula el hash que se persiste para buscar el token sin guardar su valor original.</summary>
    public static string Hash(string token)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }
}