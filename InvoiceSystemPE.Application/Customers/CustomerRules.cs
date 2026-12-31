using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Domain.Validation;

namespace InvoiceSystemPE.Application.Customers;

/// <summary>
/// Tipos de documento que se aceptan para un cliente (catálogo N.° 06) y su formato.
/// </summary>
public static class CustomerRules
{
    /// <summary>
    /// Código del catálogo 06 → nombre para la pantalla.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string> DocumentTypes = new Dictionary<string, string>
    {
        [IdentityDocumentType.Ruc] = "RUC",
        [IdentityDocumentType.Dni] = "DNI",
        [IdentityDocumentType.ForeignerCard] = "Carné de extranjería",
        [IdentityDocumentType.Passport] = "Pasaporte"
    };

    /// <summary>Identifica la regla incumplida para el número de documento.</summary>
    /// <param name="message">Mensaje de validación.</param>
    /// <returns>Código estable de la regla reconocida.</returns>
    public static string ErrorCode(string message)
    {
        return message switch
        {
            AppResponseMessages.CustomerValidation.InvalidRuc => AppResponseCodes.Messages.CustomerValidation.InvalidRuc,
            AppResponseMessages.CustomerValidation.RucLength => AppResponseCodes.Messages.CustomerValidation.RucLength,
            AppResponseMessages.CustomerValidation.DniLength => AppResponseCodes.Messages.CustomerValidation.DniLength,
            AppResponseMessages.CustomerValidation.DocumentCharacters => AppResponseCodes.Messages.CustomerValidation.DocumentCharacters,
            _ => null
        };
    }

    /// <summary>
    /// Número limpio (sin espacios, en mayúsculas) y el error si no cumple el formato del tipo.
    /// </summary>
    /// <param name="type">Valor de entrada 'type'.</param>
    /// <param name="number">Valor de entrada 'number'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static (string Number, string Error) ValidateDocument(string type, string number)
    {
        var clean = string.Concat((number ?? string.Empty).Where(c => !char.IsWhiteSpace(c))).ToUpperInvariant();
        string error = type switch
        {
            IdentityDocumentType.Ruc when !Ruc.IsValid(clean) =>
                clean.Length == 11 ? AppResponseMessages.CustomerValidation.InvalidRuc : AppResponseMessages.CustomerValidation.RucLength,
            IdentityDocumentType.Dni when clean.Length != 8 || !clean.All(char.IsAsciiDigit) => AppResponseMessages.CustomerValidation.DniLength,
            IdentityDocumentType.ForeignerCard or IdentityDocumentType.Passport
                when clean.Length is 0 or > 12 || !clean.All(char.IsAsciiLetterOrDigit) => AppResponseMessages.CustomerValidation.DocumentCharacters,
            _ => null
        };

        return (clean, error);
    }
}