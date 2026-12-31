namespace InvoiceSystemPE.Application.Shared;

/// <summary>Identifica respuestas ya envueltas, independientemente del tipo de su valor.</summary>
public interface IApiResponse
{
    /// <summary>
    /// Mensaje para el usuario.
    /// </summary>
    string Message { get; set; }

    /// <summary>
    /// Código estable del mensaje, para traducirlo.
    /// </summary>
    string MessageCode { get; }

    /// <summary>
    /// Datos adicionales; en las validaciones, el mensaje de cada campo.
    /// </summary>
    object Metadata { get; set; }

    /// <summary>
    /// Códigos estables de los mensajes de cada campo.
    /// </summary>
    IReadOnlyDictionary<string, string[]> MessageCodes { get; }
}