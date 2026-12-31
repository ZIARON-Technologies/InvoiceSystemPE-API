using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Domain.Models;

/// <summary>
/// Fila de la lista de lotes que se expone al panel, sin datos SOL ni contenido firmado.
/// </summary>
public sealed record SunatBatchSummary(string Identifier, string Type, DateOnly ReferenceDate, DateOnly GenerationDate,
    BatchSubmissionStatus Status, string Ticket, string SunatCode, string SunatMessage)
{
    /// <summary>Comprobantes que incluye el lote (para saber qué se anula sin abrirlo).</summary>
    public IReadOnlyList<BatchDocument> Documents { get; init; } = [];

    /// <summary>Fecha y hora en que se pidió la anulación (hora de Perú).</summary>
    public DateTime RequestDate { get; init; }

    /// <summary>Fecha y hora de la respuesta final de SUNAT (hora de Perú); <c>null</c> si aún no responde.</summary>
    public DateTime? ResponseDate { get; init; }
}