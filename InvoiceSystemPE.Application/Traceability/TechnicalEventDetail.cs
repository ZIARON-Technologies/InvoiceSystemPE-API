namespace InvoiceSystemPE.Application.Traceability;

/// <summary>Evento técnico tal como lo ve el personal de la plataforma (sin el identificador interno).</summary>
/// <param name="Date">Fecha (UTC).</param>
/// <param name="Source">api, worker o navegador.</param>
/// <param name="Type">Tipo de evento.</param>
/// <param name="Path">Plantilla de la ruta, pantalla o trabajo.</param>
/// <param name="Method">Método HTTP o clase de error del navegador.</param>
/// <param name="Code">Estado HTTP, si aplica.</param>
/// <param name="DurationMs">Duración, si aplica.</param>
/// <param name="Message">Tipo de error o mensaje depurado.</param>
/// <param name="Detail">Pila depurada del navegador, si la hay.</param>
/// <param name="Correlation">Código de seguimiento.</param>
/// <param name="UserPublicId">Usuario del token, si había sesión.</param>
/// <param name="CompanyPublicId">Empresa activa del token, si la había.</param>
public sealed record TechnicalEventDetail(DateTime Date, string Source, string Type, string Path, string Method, int? Code, int? DurationMs, string Message, string Detail, string Correlation, Guid? UserPublicId, Guid? CompanyPublicId);