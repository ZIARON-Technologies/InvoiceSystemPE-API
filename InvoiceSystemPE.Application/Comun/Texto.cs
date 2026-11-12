using System.Text.RegularExpressions;

namespace InvoiceSystemPE.Application.Comun;

/// <summary>Limpieza de los textos que escribe el usuario.</summary>
public static partial class Texto
{
    /// <summary>Sin espacios al inicio ni al final, y sin espacios repetidos. Vacío → null.</summary>
    public static string? Limpiar(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
        {
            return null;
        }

        return Espacios().Replace(texto.Trim(), " ");
    }

    /// <summary>Teléfono: dígitos, espacios, +, guiones y paréntesis; de 6 a 20 caracteres.</summary>
    public static bool EsTelefonoValido(string telefono) => TelefonoRegex().IsMatch(telefono);

    [GeneratedRegex(@"\s+")]
    private static partial Regex Espacios();

    [GeneratedRegex(@"^\+?[0-9 ()\-]{6,20}$")]
    private static partial Regex TelefonoRegex();
}