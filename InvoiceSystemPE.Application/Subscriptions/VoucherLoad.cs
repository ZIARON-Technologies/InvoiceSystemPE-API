namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Contenido y condiciones para registrar un voucher.</summary>
public sealed record VoucherLoad(Stream Content, long Length, Guid DestinationId, bool AcceptsTerms, string TermsJson);