namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Orden comercial y reserva promocional aún no pagada.</summary>
public sealed record OrdenCuponDetalle(OrdenContratacionDetalle Orden, string CodigoCupon, decimal PrecioBase, decimal Descuento, DateTime? ReservaVenceEl, decimal Porcentaje, int? DuracionDias, int? DuracionMeses);