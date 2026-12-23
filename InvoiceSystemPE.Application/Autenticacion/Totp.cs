using InvoiceSystemPE.Common;
using System.Security.Cryptography;
using System.Text;

namespace InvoiceSystemPE.Application.Autenticacion;

/// <summary>Implementación TOTP RFC 6238 para aplicaciones autenticadoras compatibles.</summary>
public static class Totp
{
    private const string AlfabetoBase32 = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
    private const int BytesSecreto = 20;
    private const int SegundosPorIntervalo = 30;

    /// <summary>Genera una semilla Base32 criptográficamente aleatoria.</summary>
    public static string CrearSecreto()
    {
        return CodificarBase32(RandomNumberGenerator.GetBytes(BytesSecreto));
    }

    /// <summary>Construye la URI que entiende Microsoft, Google y cualquier autenticador TOTP estándar.</summary>
    public static string CrearUriProvisionamiento(string emisor, string correo, string secreto)
    {
        var etiqueta = Uri.EscapeDataString($"{emisor}:{correo}");
        return $"otpauth://totp/{etiqueta}?secret={secreto}&issuer={Uri.EscapeDataString(emisor)}&algorithm=SHA1&digits=6&period={SegundosPorIntervalo}";
    }

    /// <summary>Valida el código actual con una tolerancia de un intervalo para relojes ligeramente desfasados.</summary>
    public static bool IntentarValidar(string secreto, string codigo, DateTime ahoraUtc, long? ultimoIntervaloAceptado, out long intervaloAceptado)
    {
        intervaloAceptado = 0;
        if (codigo?.Length != 6 || !codigo.All(char.IsAsciiDigit))
        {
            return false;
        }

        var intervaloActual = new DateTimeOffset(ahoraUtc).ToUnixTimeSeconds() / SegundosPorIntervalo;
        var bytes = DecodificarBase32(secreto);
        for (var diferencia = -1; diferencia <= 1; diferencia++)
        {
            var intervalo = intervaloActual + diferencia;
            if (ultimoIntervaloAceptado is { } ultimo && intervalo <= ultimo)
            {
                continue;
            }

            if (CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(Codigo(bytes, intervalo)), Encoding.ASCII.GetBytes(codigo)))
            {
                intervaloAceptado = intervalo;
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Calcula el código de 6 dígitos de un instante. Lo usan las pruebas (vectores del RFC 6238) y sirve para
    /// diagnosticar desfases de hora; la validación siempre pasa por <see cref="IntentarValidar"/>.
    /// </summary>
    /// <param name="secreto">Semilla en Base32.</param>
    /// <param name="ahoraUtc">Instante en UTC.</param>
    /// <returns>El código de ese intervalo.</returns>
    public static string CalcularCodigo(string secreto, DateTime ahoraUtc)
    {
        return Codigo(DecodificarBase32(secreto), new DateTimeOffset(ahoraUtc).ToUnixTimeSeconds() / SegundosPorIntervalo);
    }

    private static string Codigo(byte[] secreto, long intervalo)
    {
        Span<byte> contador = stackalloc byte[8];
        for (var indice = contador.Length - 1; indice >= 0; indice--)
        {
            contador[indice] = (byte)intervalo;
            intervalo >>= 8;
        }

        // RFC 6238 y las aplicaciones autenticadoras (Microsoft, Google) usan HMAC-SHA1 por defecto: cambiarlo dejaría
        // de generar los mismos códigos. Aquí SHA-1 no protege contraseñas ni firmas; solo deriva el código de 6 dígitos.
#pragma warning disable S4790
        using var hmac = new HMACSHA1(secreto);
#pragma warning restore S4790
        var hash = hmac.ComputeHash(contador.ToArray());
        var desplazamiento = hash[^1] & 0x0f;
        var numero = ((hash[desplazamiento] & 0x7f) << 24) | (hash[desplazamiento + 1] << 16) | (hash[desplazamiento + 2] << 8) | hash[desplazamiento + 3];

        return (numero % 1_000_000).ToString("D6");
    }

    private static string CodificarBase32(byte[] datos)
    {
        var resultado = new StringBuilder((datos.Length * 8 + 4) / 5);
        var buffer = 0;
        var bits = 0;
        foreach (var dato in datos)
        {
            buffer = (buffer << 8) | dato;
            bits += 8;
            while (bits >= 5)
            {
                resultado.Append(AlfabetoBase32[(buffer >> (bits - 5)) & 31]);
                bits -= 5;
            }
        }

        if (bits > 0)
        {
            resultado.Append(AlfabetoBase32[(buffer << (5 - bits)) & 31]);
        }

        return resultado.ToString();
    }

    private static byte[] DecodificarBase32(string valor)
    {
        var buffer = 0;
        var bits = 0;
        var resultado = new List<byte>();
        foreach (var caracter in valor.Where(c => c != '=' && !char.IsWhiteSpace(c)))
        {
            var indice = AlfabetoBase32.IndexOf(char.ToUpperInvariant(caracter));
            if (indice < 0)
            {
                throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message008, nameof(valor));
            }

            buffer = (buffer << 5) | indice;
            bits += 5;
            if (bits >= 8)
            {
                resultado.Add((byte)(buffer >> (bits - 8)));
                bits -= 8;
            }
        }

        return [.. resultado];
    }
}