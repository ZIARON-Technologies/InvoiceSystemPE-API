namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Resultado de revisión de una transferencia, sin referencias bancarias ni ruta de evidencia.</summary>
public sealed record ResolvedVoucherDetail(Guid PublicId, Guid PublicIdAccount, string NameAccount, Guid PublicIdOrder, string Plan, string Cycle, decimal Amount, DateTime ReceivedAt, bool Approved, DateTime? ResolvedAt, Guid? ResolvedBy, string Reason, TransferDestinationDetail Destination = null);