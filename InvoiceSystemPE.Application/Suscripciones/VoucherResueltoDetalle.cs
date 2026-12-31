namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Resultado de revisión de una transferencia, sin referencias bancarias ni ruta de evidencia.</summary>
public sealed record VoucherResueltoDetalle(Guid IdPublico, Guid CuentaIdPublico, string CuentaNombre, Guid OrdenIdPublico, string Plan, string Ciclo, decimal Importe, DateTime RecibidoEl, bool Aprobado, DateTime? ResueltoEl, Guid? ResueltoPor, string Motivo, DestinoTransferenciaDetalle Destino = null);