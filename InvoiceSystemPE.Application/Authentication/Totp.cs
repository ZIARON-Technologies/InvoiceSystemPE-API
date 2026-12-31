using InvoiceSystemPE.Common;
using System.Security.Cryptography;
using System.Text;

namespace InvoiceSystemPE.Application.Authentication;

/// <summary>Implementación TOTP RFC 6238 para aplicaciones autenticadoras compatibles.</summary>
public static class Totp
{
    private const string Base32Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
    private const int SecretBytes = 20;
    private const int SecondsByInterval = 30;

    /// <summary>Genera una semilla Base32 criptográficamente aleatoria.</summary>
    public static string CreateSecret()
    {
        return EncodeBase32(RandomNumberGenerator.GetBytes(SecretBytes));
    }

    /// <summary>Construye la URI que entiende Microsoft, Google y cualquier autenticador TOTP estándar.</summary>
    public static string CreateProvisioningUri(string issuer, string email, string secret)
    {
        var label = Uri.EscapeDataString($"{issuer}:{email}");
        return $"otpauth://totp/{label}?secret={secret}&issuer={Uri.EscapeDataString(issuer)}&algorithm=SHA1&digits=6&period={SecondsByInterval}";
    }

    /// <summary>Valida el código actual con una tolerancia de un intervalo para relojes ligeramente desfasados.</summary>
    public static bool TryValidate(string secret, string code, DateTime nowUtc, long? acceptedLastInterval, out long acceptedInterval)
    {
        acceptedInterval = 0;
        if (code?.Length != 6 || !code.All(char.IsAsciiDigit))
        {
            return false;
        }

        var currentInterval = new DateTimeOffset(nowUtc).ToUnixTimeSeconds() / SecondsByInterval;
        var bytes = DecodeBase32(secret);
        for (var difference = -1; difference <= 1; difference++)
        {
            var interval = currentInterval + difference;
            if (acceptedLastInterval is { } last && interval <= last)
            {
                continue;
            }

            if (CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(Code(bytes, interval)), Encoding.ASCII.GetBytes(code)))
            {
                acceptedInterval = interval;
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Calcula el código de 6 dígitos de un instante. Lo usan las pruebas (vectores del RFC 6238) y sirve para
    /// diagnosticar desfases de hora; la validación siempre pasa por <see cref="TryValidate"/>.
    /// </summary>
    /// <param name="secret">Semilla en Base32.</param>
    /// <param name="nowUtc">Instante en UTC.</param>
    /// <returns>El código de ese intervalo.</returns>
    public static string CalculateCode(string secret, DateTime nowUtc)
    {
        return Code(DecodeBase32(secret), new DateTimeOffset(nowUtc).ToUnixTimeSeconds() / SecondsByInterval);
    }

    private static string Code(byte[] secret, long interval)
    {
        Span<byte> counter = stackalloc byte[8];
        for (var index = counter.Length - 1; index >= 0; index--)
        {
            counter[index] = (byte)interval;
            interval >>= 8;
        }

        // RFC 6238 y las aplicaciones autenticadoras (Microsoft, Google) usan HMAC-SHA1 por defecto: cambiarlo dejaría
        // de generar los mismos códigos. Aquí SHA-1 no protege contraseñas ni firmas; solo deriva el código de 6 dígitos.
#pragma warning disable S4790
        using var hmac = new HMACSHA1(secret);
#pragma warning restore S4790
        var hash = hmac.ComputeHash(counter.ToArray());
        var offset = hash[^1] & 0x0f;
        var number = ((hash[offset] & 0x7f) << 24) | (hash[offset + 1] << 16) | (hash[offset + 2] << 8) | hash[offset + 3];

        return (number % 1_000_000).ToString("D6");
    }

    private static string EncodeBase32(byte[] data)
    {
        var result = new StringBuilder((data.Length * 8 + 4) / 5);
        var buffer = 0;
        var bits = 0;
        foreach (var datum in data)
        {
            buffer = (buffer << 8) | datum;
            bits += 8;
            while (bits >= 5)
            {
                result.Append(Base32Alphabet[(buffer >> (bits - 5)) & 31]);
                bits -= 5;
            }
        }

        if (bits > 0)
        {
            result.Append(Base32Alphabet[(buffer << (5 - bits)) & 31]);
        }

        return result.ToString();
    }

    private static byte[] DecodeBase32(string value)
    {
        var buffer = 0;
        var bits = 0;
        var result = new List<byte>();
        foreach (var character in value.Where(c => c != '=' && !char.IsWhiteSpace(c)))
        {
            var index = Base32Alphabet.IndexOf(char.ToUpperInvariant(character));
            if (index < 0)
            {
                throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message008, nameof(value));
            }

            buffer = (buffer << 5) | index;
            bits += 5;
            if (bits >= 8)
            {
                result.Add((byte)(buffer >> (bits - 8)));
                bits -= 8;
            }
        }

        return [.. result];
    }
}