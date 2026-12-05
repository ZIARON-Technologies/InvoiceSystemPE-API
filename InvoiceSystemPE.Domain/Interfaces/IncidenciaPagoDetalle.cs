namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Información mínima de una incidencia de pago pendiente de revisión.</summary>
public sealed record IncidenciaPagoDetalle(Guid PagoId, Guid CuentaId, string Cuenta, decimal Importe, string Moneda, long CentimosDevueltos, bool Disputa, bool Reversion, DateTime VerificadoEl);