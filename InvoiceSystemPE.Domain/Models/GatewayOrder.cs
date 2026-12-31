namespace InvoiceSystemPE.Domain.Models;

/// <summary>Referencia y datos devueltos por la pasarela, todavía sin confirmar el pago.</summary>
public sealed record GatewayOrder(string Id, long Cents, string Currency, string Number, string Status);