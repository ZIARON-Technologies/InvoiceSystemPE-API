namespace InvoiceSystemPE.Application.Documents;

/// <summary>Datos que el panel necesita para abrir WhatsApp con un comprobante compartido.</summary>
public sealed record DocumentShareLinkDetail(long Id, string DocumentUrl, string UrlWhatsApp, DateTime ExpiresAt);