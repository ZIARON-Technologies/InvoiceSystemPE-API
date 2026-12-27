using InvoiceSystemPE.Common;
using System.Text.Json.Serialization;

namespace InvoiceSystemPE.Application.Comun;

/// <summary>Identifica respuestas ya envueltas, independientemente del tipo de su valor.</summary>
public interface IApiResponse { }

/// <summary>
/// Contrato uniforme de Liquidación Peajes para respuestas JSON; archivos descargables no usan envoltorio.
/// </summary>
/// <param name="status">Indica si la operación fue exitosa.</param>
/// <param name="value">Datos de la respuesta.</param>
/// <param name="message">Mensaje para el usuario.</param>
/// <param name="errorCode">Código del error, si lo hay.</param>
/// <param name="metadata">Datos adicionales (por ejemplo, errores por campo).</param>
/// <param name="messageCode">Identificador del mensaje, si se conoce explícitamente.</param>
/// <param name="messageCodes">Identificadores de los mensajes de validación por campo.</param>
[JsonConverter(typeof(ApiResponseJsonConverterFactory))]
public sealed partial class ApiResponse<T>(bool status, T value, string message, string errorCode = null, object metadata = null, string messageCode = null, IReadOnlyDictionary<string, string[]> messageCodes = null) : IApiResponse
{
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public bool Status { get; set; } = status;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public T Value { get; set; } = value;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Message { get; set; } = message;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string ErrorCode { get; set; } = errorCode;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public object Metadata { get; set; } = metadata;
    /// <summary>Código trazable del mensaje fijo, cuando está incluido en el catálogo.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string MessageCode { get; set; } = messageCode ?? AppResponseCodes.FindMessageCode(message);
    /// <summary>Códigos identificados para los mensajes de validación de cada campo.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyDictionary<string, string[]> MessageCodes { get; init; } = messageCodes;

    /// <summary>Estado HTTP asociado al resultado; no forma parte del contenido JSON.</summary>
    [JsonIgnore]
    public int HttpStatusCode { get; init; } = EstadoHttp(status, errorCode);

    /// <summary>Estado HTTP del resultado: 200 si fue correcto; si no, el código de error numérico o 500.</summary>
    /// <param name="status">Indica si la operación fue correcta.</param>
    /// <param name="errorCode">Código de error recibido.</param>
    /// <returns>El estado HTTP.</returns>
    private static int EstadoHttp(bool status, string errorCode)
    {
        if (status)
        {
            return 200;
        }

        return int.TryParse(errorCode, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var estado) ? estado : 500;
    }

    /// <summary>Asigna el mensaje de la operación solo cuando el resultado es satisfactorio.</summary>
    /// <param name="message">Mensaje de éxito de la operación.</param>
    /// <param name="messageCode">Código estable del mensaje.</param>
    /// <returns>El mismo resultado, con el mensaje de éxito si corresponde.</returns>
    public ApiResponse<T> WithSuccessMessage(string message, string messageCode)
    {
        if (Status)
        {
            Message = message;
            MessageCode = messageCode;
        }

        return this;
    }
}