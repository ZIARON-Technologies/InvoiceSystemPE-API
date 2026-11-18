using System.Text.RegularExpressions;

namespace InvoiceSystemPE.Application.Comun;

/// <summary>
/// Limpieza de los textos que escribe el usuario.
/// </summary>
public static partial class Texto
{
    /// <summary>
    /// Sin espacios al inicio ni al final, y sin espacios repetidos. Vacío → null.
    /// </summary>
    /// <param name="texto">Texto que se utilizará en la operación.</param>
    /// <returns>El resultado de la operación.</returns>
    public static string Limpiar(string texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
        {
            return null;
        }

        return Espacios().Replace(texto.Trim(), " ");
    }

    /// <summary>
    /// Teléfono: dígitos, espacios, +, guiones y paréntesis; de 6 a 20 caracteres.
    /// </summary>
    /// <param name="telefono">Valor de entrada 'telefono'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static bool EsTelefonoValido(string telefono)
    {
        return TelefonoRegex().IsMatch(telefono);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [GeneratedRegex(@"\s+")]
    private static partial Regex Espacios();

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [GeneratedRegex(@"^\+?[0-9 ()\-]{6,20}$")]
    private static partial Regex TelefonoRegex();
}