namespace InvoiceSystemPE.Application.Documents;

/// <summary>
/// Percepción de una factura con tipo de operación 2001 (solo al contado).
/// </summary>
/// <param name="Code">51 venta interna (2 %), 52 combustible (1 %) o 53 agente de percepción (0,5 %).</param>
public sealed record PerceptionData(string Code);