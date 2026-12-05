namespace InvoiceSystemPE.WebAPI.Respuestas;

/// <summary>
/// Contrato uniforme de Liquidación Peajes para respuestas JSON; archivos descargables no usan envoltorio.
/// </summary>
/// <param name="status">Indica si la operación fue exitosa.</param>
/// <param name="value">Datos de la respuesta.</param>
/// <param name="message">Mensaje para el usuario.</param>
/// <param name="errorCode">Código del error, si lo hay.</param>
/// <param name="metadata">Datos adicionales (por ejemplo, errores por campo).</param>
public sealed class ApiResponse<T>(bool status, T value, string message, string errorCode = null, object metadata = null)
{
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public bool Status { get; init; } = status;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public T Value { get; init; } = value;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Message { get; init; } = message;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string ErrorCode { get; init; } = errorCode;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public object Metadata { get; init; } = metadata;
}