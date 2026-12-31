using System.Security.Cryptography;
using System.Text;

namespace InvoiceSystemPE.Application.Authentication;

/// <summary>
/// Tokens de refresco: aleatorios, y en la base solo su hash.
/// </summary>
public static class RefreshTokens
{
    /// <summary>
    /// 384 bits aleatorios en Base64 apto para URL y cookies.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    public static string Generate()
    {
        return Convert.ToBase64String(RandomNumberGenerator.GetBytes(48)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    /// <summary>
    /// SHA-256 en hexadecimal.
    /// </summary>
    /// <param name="token">Valor de entrada 'token'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static string Hash(string token)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }
}