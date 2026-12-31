namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Necesidades comerciales estimadas y clave para evitar solicitudes duplicadas.</summary>
public sealed record CustomPlanRequestInput(Guid IdempotencyKey, int Companies, int Users, int MonthlyDocuments, bool RequiresApi, string Detail);