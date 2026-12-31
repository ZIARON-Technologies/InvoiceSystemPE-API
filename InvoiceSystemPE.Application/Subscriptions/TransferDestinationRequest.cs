namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Datos de un destino para transferencias de la plataforma.</summary>
public sealed record TransferDestinationRequest(string EntityCode, string Holder, string Currency, string AccountNumber, string Cci);