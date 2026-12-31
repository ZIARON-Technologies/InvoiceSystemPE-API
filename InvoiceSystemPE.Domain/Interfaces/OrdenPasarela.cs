namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Referencia y datos devueltos por la pasarela, todavía sin confirmar el pago.</summary>
public sealed record OrdenPasarela(string Id, long Centimos, string Moneda, string Numero, string Estado);