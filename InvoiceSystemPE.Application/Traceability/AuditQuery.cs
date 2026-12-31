namespace InvoiceSystemPE.Application.Traceability;

/// <summary>Filtros de la consulta de auditoría tal como llegan de la API (identificadores públicos).</summary>
/// <param name="AccountId">Cuenta (solo plataforma).</param>
/// <param name="CompanyId">Empresa (solo plataforma; en la consulta de una empresa se usa siempre la empresa activa).</param>
/// <param name="UserId">Usuario que actuó.</param>
/// <param name="Action">Inicio del código de acción, por ejemplo <c>comprobante.</c>.</param>
/// <param name="Result">exito, denegado o fallido.</param>
/// <param name="From">Desde (UTC). Por defecto, hace 7 días.</param>
/// <param name="Until">Hasta (UTC). Por defecto, ahora.</param>
/// <param name="Correlation">Identificador de seguimiento.</param>
/// <param name="PageNumber">Página, desde 1.</param>
/// <param name="Size">Registros por página, entre 1 y 100.</param>
public sealed record AuditQuery(Guid? AccountId, Guid? CompanyId, Guid? UserId, string Action, string Result, DateTime? From, DateTime? Until, string Correlation, int PageNumber = 1, int Size = 50);