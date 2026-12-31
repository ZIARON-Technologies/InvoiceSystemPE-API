namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Datos de un destino bancario administrado por la plataforma.</summary>
public sealed record TransferDestinationDetail(Guid PublicId, string EntityCode, string Entity, string Holder, string Currency, string AccountNumber, string Cci, bool Active);