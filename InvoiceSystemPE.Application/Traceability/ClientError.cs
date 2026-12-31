namespace InvoiceSystemPE.Application.Traceability;

/// <summary>Error que reporta el navegador. Nada de esto identifica al usuario: eso sale del token, si lo hay.</summary>
/// <param name="Type">Clase de error: error, promesa o http.</param>
/// <param name="Message">Mensaje del error (hasta 500 caracteres).</param>
/// <param name="Path">Pantalla donde ocurrió (sin parámetros ni fragmento).</param>
/// <param name="Stack">Pila del error (hasta 4000 caracteres).</param>
/// <param name="Version">Versión del frontend.</param>
/// <param name="Correlation">Código de seguimiento de la respuesta de la API relacionada, si lo hubo.</param>
public sealed record ClientError(string Type, string Message, string Path, string Stack, string Version, string Correlation);