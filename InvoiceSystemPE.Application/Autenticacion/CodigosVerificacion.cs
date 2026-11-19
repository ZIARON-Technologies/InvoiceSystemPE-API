using System.Security.Cryptography;

namespace InvoiceSystemPE.Application.Autenticacion;

/// <summary>Códigos numéricos cortos (seis dígitos) para enviar por correo o, a futuro, por SMS.</summary>
public static class CodigosVerificacion
{
    /// <summary>Genera un código aleatorio de seis dígitos (con ceros a la izquierda).</summary>
    public static string Generar()
    {
        return RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
    }

    /// <summary>Quita espacios y guiones que el usuario pueda escribir.</summary>
    public static string Normalizar(string codigo)
    {
        return new string((codigo ?? string.Empty).Where(char.IsAsciiDigit).ToArray());
    }
}