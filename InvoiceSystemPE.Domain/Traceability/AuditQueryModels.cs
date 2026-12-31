namespace InvoiceSystemPE.Domain.Traceability;

/// <summary>Filtros de la consulta de auditoría (los identificadores ya resueltos a internos).</summary>
/// <param name="AccountId">Cuenta (opcional).</param>
/// <param name="CompanyId">Empresa (opcional; obligatoria en la consulta de una empresa).</param>
/// <param name="UserId">Usuario (opcional).</param>
/// <param name="PrefixAction">Inicio del código de acción (opcional), por ejemplo <c>comprobante.</c>.</param>
/// <param name="Result">Resultado (opcional).</param>
/// <param name="From">Desde (UTC, inclusive).</param>
/// <param name="Until">Hasta (UTC, exclusivo).</param>
/// <param name="Correlation">Identificador de seguimiento (opcional).</param>
/// <param name="PageNumber">Página, desde 1.</param>
/// <param name="Size">Registros por página.</param>
public sealed record AuditFilter(int? AccountId, int? CompanyId, int? UserId, string PrefixAction, string Result, DateTime From, DateTime Until, string Correlation, int PageNumber, int Size);