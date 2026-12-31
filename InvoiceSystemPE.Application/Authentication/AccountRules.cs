using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using System.Net.Mail;

namespace InvoiceSystemPE.Application.Authentication;

/// <summary>
/// Reglas para registrar e iniciar sesión. El frontend muestra las mismas reglas al escribir.
/// </summary>
public static class AccountRules
{

    /// <summary>
    /// Define el valor constante MinPassword.
    /// </summary>
    public const int MinPassword = 8;

    /// <summary>
    /// Define el valor constante MaxPassword.
    /// </summary>
    public const int MaxPassword = 100;

    /// <summary>
    /// Define el valor constante MaxName.
    /// </summary>
    public const int MaxName = 80;

    /// <summary>
    /// Define el valor constante MaxEmail.
    /// </summary>
    public const int MaxEmail = 254;

    /// <summary>
    /// Correo en minúsculas y sin espacios: es el usuario de inicio de sesión.
    /// </summary>
    /// <param name="email">Valor de entrada 'email'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static string NormalizeEmail(string email)
    {
        return (email ?? string.Empty).Trim().ToLowerInvariant();
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="email">Valor de entrada 'email'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static bool IsValidEmail(string email)
    {
        if (email.Length is 0 or > MaxEmail || email.Contains(' ', StringComparison.Ordinal))
        {
            return false;
        }

        return MailAddress.TryCreate(email, out var address)
            && address.Address == email
            && address.Host.Contains('.', StringComparison.Ordinal);
    }

    /// <summary>
    /// Mínimo 8 caracteres, con al menos una letra y un número. Devuelve el mensaje de error o null.
    /// </summary>
    /// <param name="password">Valor de entrada 'password'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static string ValidatePassword(string password)
    {
        return ValidatePasswordWithCode(password).Message;
    }

    /// <summary>Valida la contraseña y devuelve el código estable asociado a cada regla.</summary>
    /// <param name="password">Contraseña que se validará.</param>
    /// <returns>Mensaje y código de la primera regla incumplida, o valores nulos.</returns>
    public static (string Message, string Code) ValidatePasswordWithCode(string password)
    {
        if (string.IsNullOrEmpty(password) || password.Length < MinPassword)
        {
            return (AppResponseMessages.Password.MinimumLength(MinPassword), AppResponseCodes.Messages.Password.MinimumLength);
        }

        if (password.Length > MaxPassword)
        {
            return (AppResponseMessages.Password.MaximumLength(MaxPassword), AppResponseCodes.Messages.Password.MaximumLength);
        }

        if (!password.Any(char.IsLetter) || !password.Any(char.IsDigit))
        {
            return (AppResponseMessages.Password.RequiresLettersAndNumbers, AppResponseCodes.Messages.Password.RequiresLettersAndNumbers);
        }

        return (null, null);
    }

    /// <summary>
    /// Valida los datos del registro. Las claves del diccionario son los nombres de los campos (camelCase).
    /// </summary>
    /// <param name="request">Datos solicitados para la operación.</param>
    /// <param name="email">Valor de entrada 'email'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static ValidationErrors ValidateRecord(SignUpCommand request, string email)
    {
        var errors = new ValidationErrors();
        ValidateName(errors, "names", request.Names, AppResponseMessages.ValidationFragments.YourNames);
        ValidateSurnames(errors, request.PaternalSurname, request.MaternalSurname, AppResponseMessages.ValidationFragments.YourPossessive);

        if (!IsValidEmail(email))
        {
            errors.AddError("email", AppResponseMessages.BusinessErrors.Validation003, AppResponseCodes.Messages.BusinessErrors.Validation003);
        }

        var (Message, Code) = ValidatePasswordWithCode(request.Password);
        if (Message is { } passwordError)
        {
            errors.AddError("password", passwordError, Code);
        }

        return errors;
    }

    /// <summary>
    /// Apellido paterno y materno, los dos obligatorios. Los errores van en <c>paternalSurname</c> y
    /// <c>maternalSurname</c>.
    /// </summary>
    /// <param name="errors">Errores por campo donde se agregan los que se encuentren.</param>
    /// <param name="paternal">Apellido paterno recibido.</param>
    /// <param name="maternal">Apellido materno recibido.</param>
    /// <param name="possessive">"tu" cuando lo escribe la propia persona; "su" cuando lo escribe otra.</param>
    public static void ValidateSurnames(Dictionary<string, string> errors, string paternal, string maternal, string possessive)
    {
        ValidateName(errors, "paternalSurname", paternal, string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.ValidationFragments.PaternalSurname, possessive));
        ValidateName(errors, "maternalSurname", maternal, string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.ValidationFragments.MaternalSurname, possessive));
    }

    /// <summary>
    /// Valida la información recibida.
    /// </summary>
    /// <param name="errors">Valor de entrada 'errors'.</param>
    /// <param name="field">Valor de entrada 'field'.</param>
    /// <param name="value">Valor de entrada 'value'.</param>
    /// <param name="text">Texto que se utilizará en la operación.</param>
    private static void ValidateName(Dictionary<string, string> errors, string field, string value, string text)
    {
        var clean = value?.Trim() ?? string.Empty;
        if (clean.Length == 0)
        {
            AddError(errors, field, AppResponseMessages.Dynamic.EnterValue(text), AppResponseCodes.Messages.Dynamic.EnterValue);
        }
        else
        {
            if (clean.Length > MaxName)
            {
                AddError(errors, field, AppResponseMessages.Dynamic.MaximumCharacters(MaxName), AppResponseCodes.Messages.Dynamic.MaximumCharacters);
            }
        }
    }
    /// <summary>Agrega un error manteniendo su código cuando el destino lo admite.</summary>
    private static void AddError(Dictionary<string, string> errors, string field, string message, string code)
    {
        if (errors is ValidationErrors traceable)
        {
            traceable.AddError(field, message, code);
        }
        else
        {
            errors[field] = message;
        }
    }
}