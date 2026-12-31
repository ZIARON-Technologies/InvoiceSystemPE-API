namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Desglose promocional que el propietario confirma antes del pago.</summary>
public sealed record CondicionesCupon(string Codigo, decimal Porcentaje, decimal PrecioBase, decimal Descuento, int? DuracionDias, int? DuracionMeses, DateTime? ReservaVenceEl);