namespace InvoiceSystemPE.WebAPI.Respuestas;

/// <summary>Contrato uniforme de Liquidación Peajes para respuestas JSON; archivos descargables no usan envoltorio.</summary>
public sealed class ApiResponse<T>
{
    public bool Status { get; init; }
    public T? Value { get; init; }
    public string Message { get; init; } = null!;
    public string? ErrorCode { get; init; }
    public object? Metadata { get; init; }

    public ApiResponse(bool status, T? value, string message, string? errorCode = null, object? metadata = null)
    {
        Status = status;
        Value = value;
        Message = message;
        ErrorCode = errorCode;
        Metadata = metadata;
    }
}