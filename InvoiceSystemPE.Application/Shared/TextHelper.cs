using System.Text.RegularExpressions;

namespace InvoiceSystemPE.Application.Shared;

/// <summary>
/// Limpieza de los textos que escribe el usuario.
/// </summary>
public static partial class TextHelper
{
    /// <summary>
    /// Sin espacios al inicio ni al final, y sin espacios repetidos. Vacío → null.
    /// </summary>
    /// <param name="text">Texto que se utilizará en la operación.</param>
    /// <returns>El resultado de la operación.</returns>
    public static string Clean(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        return Spaces().Replace(text.Trim(), " ");
    }

    /// <summary>
    /// Teléfono: dígitos, espacios, +, guiones y paréntesis; de 6 a 20 caracteres.
    /// </summary>
    /// <param name="phone">Valor de entrada 'phone'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static bool IsValidPhone(string phone)
    {
        return RegexPhone().IsMatch(phone);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [GeneratedRegex(@"^\+?[0-9 ()\-]{6,20}$")]
    private static partial Regex RegexPhone();
}