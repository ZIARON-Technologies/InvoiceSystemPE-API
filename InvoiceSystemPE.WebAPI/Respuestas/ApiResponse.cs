namespace InvoiceSystemPE.WebAPI.Respuestas;

/// <summary>
/// Contrato uniforme de Liquidación Peajes para respuestas JSON; archivos descargables no usan envoltorio.
/// </summary>
public sealed class ApiResponse<T>
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public bool Status { get; init; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public T Value { get; init; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Message { get; init; } = null!;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string ErrorCode { get; init; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public object Metadata { get; init; }

    public ApiResponse(bool status, T value, string message, string errorCode = null, object metadata = null)
    {
        Status = status;
        Value = value;
        Message = message;
        ErrorCode = errorCode;
        Metadata = metadata;
    }
}