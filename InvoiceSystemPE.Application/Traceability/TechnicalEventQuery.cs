namespace InvoiceSystemPE.Application.Traceability;

/// <summary>Filtros de la consulta de eventos técnicos.</summary>
/// <param name="Source">api, worker o navegador.</param>
/// <param name="Type">Tipo de evento.</param>
/// <param name="From">Desde (UTC). Por defecto, hace 7 días.</param>
/// <param name="Until">Hasta (UTC). Por defecto, ahora.</param>
/// <param name="Correlation">Identificador de seguimiento.</param>
/// <param name="PageNumber">Página, desde 1.</param>
/// <param name="Size">Registros por página, entre 1 y 100.</param>
public sealed record TechnicalEventQuery(string Source, string Type, DateTime? From, DateTime? Until, string Correlation, int PageNumber = 1, int Size = 50);