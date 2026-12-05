using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Datos contrastados para reservar un uso promocional a una orden.</summary>
public sealed record SolicitudReservaCupon(int CuentaId, Guid PropietarioId, string CodigoPlan, CicloFacturacion Ciclo, string CodigoCupon, decimal PrecioEsperado, decimal DescuentoEsperado, Guid ClaveIdempotencia, DateTime ReservaVenceEl);