using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Application.Batches;

/// <summary>
/// Resultado de crear un lote RA o RC.
/// </summary>
public sealed record CreatedBatch(string Type, string Identifier, BatchSubmissionStatus Status);