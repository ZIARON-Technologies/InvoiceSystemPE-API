using System.Security.Cryptography;
using System.Text;

namespace InvoiceSystemPE.Application.Autenticacion;

/// <summary>Tokens de refresco: aleatorios, y en la base solo su hash.</summary>
public static class TokensRefresco
{
    /// <summary>384 bits aleatorios en Base64 apto para URL y cookies.</summary>
    public static string Generar() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(48)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    /// <summary>SHA-256 en hexadecimal.</summary>
    public static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}