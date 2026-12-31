using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Domain.Models;

/// <summary>
/// Detalle del lote con sus comprobantes asociados.
/// </summary>
public sealed record SunatBatchDetail(string Identifier, string Type, DateOnly ReferenceDate, DateOnly GenerationDate,
    BatchSubmissionStatus Status, string Ticket, string SunatCode, string SunatMessage, IReadOnlyList<string> Documents);