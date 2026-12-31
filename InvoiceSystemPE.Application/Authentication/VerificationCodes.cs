using System.Security.Cryptography;

namespace InvoiceSystemPE.Application.Authentication;

/// <summary>Códigos numéricos cortos (seis dígitos) para enviar por correo o, a futuro, por SMS.</summary>
public static class VerificationCodes
{
    /// <summary>Genera un código aleatorio de seis dígitos (con ceros a la izquierda).</summary>
    public static string Generate()
    {
        return RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
    }

    /// <summary>Quita espacios y guiones que el usuario pueda escribir.</summary>
    public static string Normalize(string code)
    {
        return new string([.. (code ?? string.Empty).Where(char.IsAsciiDigit)]);
    }
}