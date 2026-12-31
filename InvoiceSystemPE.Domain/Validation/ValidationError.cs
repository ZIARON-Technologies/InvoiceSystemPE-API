namespace InvoiceSystemPE.Domain.Validation;

/// <summary>Agrega un error de validación con su código trazable opcional.</summary>
/// <param name="field">Campo afectado.</param>
/// <param name="message">Mensaje de validación.</param>
/// <param name="messageCode">Código del mensaje.</param>
internal delegate void ValidationErrorHandler(string field, string message, string messageCode = null);

/// <summary>
/// Un problema encontrado al validar un comprobante antes de enviarlo.
/// </summary>
/// <param name="Field">Dato observado, en notación de la API: "cliente.documentNumber", "items[2].cantidad"…</param>
/// <param name="Message">Explicación para el usuario, en español.</param>
/// <param name="MessageCode">Código estable del mensaje cuando se conoce.</param>
public sealed record ValidationError(string Field, string Message, string MessageCode = null);