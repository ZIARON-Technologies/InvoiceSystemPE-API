namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Conteos y cursor del recorrido, sin datos de titulares ni tarjetas.</summary>
public sealed record RenewalBatchResult(long Cursor, int Evaluated, int Verified, int Pending, int Errors);