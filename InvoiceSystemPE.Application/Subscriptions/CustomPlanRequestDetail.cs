namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Solicitud registrada; no implica oferta, contratación ni cobro.</summary>
public sealed record CustomPlanRequestDetail(Guid Id, long Cursor, int Companies, int Users, int MonthlyDocuments, bool RequiresApi, string Detail, DateTime RequestedAt, DateTime? WithdrawnAt, DateTime? ClosedAt, string ClosingReason);