namespace InvoiceSystemPE.Domain.Traceability;

/// <summary>Filtros de la consulta de eventos técnicos.</summary>
/// <param name="Source">Origen (opcional).</param>
/// <param name="Type">Tipo (opcional).</param>
/// <param name="From">Desde (UTC, inclusive).</param>
/// <param name="Until">Hasta (UTC, exclusivo).</param>
/// <param name="Correlation">Identificador de seguimiento (opcional).</param>
/// <param name="PageNumber">Página, desde 1.</param>
/// <param name="Size">Registros por página.</param>
public sealed record TechnicalEventFilter(string Source, string Type, DateTime From, DateTime Until, string Correlation, int PageNumber, int Size);