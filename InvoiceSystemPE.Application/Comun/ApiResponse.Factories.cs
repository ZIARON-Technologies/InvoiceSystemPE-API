using InvoiceSystemPE.Common;

namespace InvoiceSystemPE.Application.Comun;

/// <summary>
/// Por qué no se pudo hacer una operación. La API lo traduce a su código HTTP.
/// </summary>
public enum ErrorType
{
    /// <summary>
    /// Datos que no cumplen las reglas (detalle por field). HTTP 400.
    /// </summary>
    Invalid = 1,
    /// <summary>
    /// HTTP 404.
    /// </summary>
    NotFound,
    /// <summary>
    /// Ya existe o choca con otro registro. HTTP 409.
    /// </summary>
    Conflict,
    /// <summary>
    /// No está permitido (aunque los datos sean válidos). HTTP 403.
    /// </summary>
    Forbidden
}

/// <summary>
/// Resultado de un caso de uso: el valor, o el error con un mensaje claro para el usuario.
/// </summary>
public sealed partial class ApiResponse<T>
{
    private ApiResponse(T value, ErrorType? error, string message, IReadOnlyDictionary<string, string> errors, string messageCode = null, IReadOnlyDictionary<string, string[]> messageCodes = null)
        : this(error is null, value, message, error switch
        {
            ErrorType.Invalid => "400",
            ErrorType.NotFound => "404",
            ErrorType.Conflict => "409",
            ErrorType.Forbidden => "403",
            _ => null
        }, errors?.ToDictionary(entry => entry.Key, entry => new[] { entry.Value }), messageCode, messageCodes)
    {
        FailureType = error;
        FieldErrors = errors ?? new Dictionary<string, string>();
    }

    /// <summary>Tipo interno del error de la operación.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public ErrorType? FailureType { get; private init; }

    /// <summary>Errores de validación por campo.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public IReadOnlyDictionary<string, string> FieldErrors { get; private init; } = new Dictionary<string, string>();

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="value">Valor de la operación.</param>
    /// <param name="message">Mensaje de la operación, cuando corresponde.</param>
    /// <param name="messageCode">Código estable del mensaje.</param>
    /// <returns>El resultado de la operación.</returns>
    public static ApiResponse<T> Ok(T value, string message = null, string messageCode = null)
    {
        return new(true, value, message, messageCode: messageCode);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="errors">Errores por campo.</param>
    /// <param name="messageCode">Código trazable del mensaje, si se conoce.</param>
    /// <param name="messageCodes">Códigos trazables de los errores por campo.</param>
    /// <returns>El resultado de la operación.</returns>
    public static ApiResponse<T> Invalid(IReadOnlyDictionary<string, string> errors, string messageCode = null, IReadOnlyDictionary<string, string[]> messageCodes = null)
    {
        var codes = new Dictionary<string, string[]>(StringComparer.Ordinal);
        var provided = messageCodes ?? (errors as ValidationErrors)?.MessageCodes;
        if (provided is not null)
        {
            foreach (var (field, values) in provided)
            {
                codes[field] = values;
            }
        }

        if (errors is not null)
        {
            foreach (var (field, message) in errors)
            {
                var code = AppResponseCodes.FindMessageCode(message);
                if (code is not null)
                {
                    codes.TryAdd(field, [code]);
                }
            }
        }

        return new(default, ErrorType.Invalid, AppResponseMessages.Error.InvalidData, errors, messageCode ?? AppResponseCodes.Messages.Error.InvalidData, codes.Count == 0 ? null : codes);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="field">Nombre del campo.</param>
    /// <param name="message">Mensaje que describe el error.</param>
    /// <param name="messageCode">Código trazable del mensaje, si se conoce.</param>
    /// <returns>El resultado de la operación.</returns>
    public static ApiResponse<T> Invalid(string field, string message, string messageCode = null)
    {
        return Invalid(new Dictionary<string, string> { [field] = message }, messageCodes: messageCode is null ? null : new Dictionary<string, string[]> { [field] = [messageCode] });
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="message">Mensaje que describe el error.</param>
    /// <param name="messageCode">Código trazable del mensaje, si se conoce.</param>
    /// <returns>El resultado de la operación.</returns>
    public static ApiResponse<T> NotFound(string message, string messageCode = null)
    {
        return new(default, ErrorType.NotFound, message, null, messageCode);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="message">Mensaje que describe el error.</param>
    /// <param name="messageCode">Código trazable del mensaje, si se conoce.</param>
    /// <returns>El resultado de la operación.</returns>
    public static ApiResponse<T> Conflict(string message, string messageCode = null)
    {
        return new(default, ErrorType.Conflict, message, null, messageCode);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="message">Mensaje que describe el error.</param>
    /// <param name="messageCode">Código trazable del mensaje, si se conoce.</param>
    /// <returns>El resultado de la operación.</returns>
    public static ApiResponse<T> Forbidden(string message, string messageCode = null)
    {
        return new(default, ErrorType.Forbidden, message, null, messageCode);
    }
}

/// <summary>
/// Una página de resultados y el total de coincidencias.
/// </summary>
public sealed record Pagina<T>(IReadOnlyList<T> Items, int Total, int NumeroPagina, int Tamano);