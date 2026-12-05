using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Cálculo informativo de una renovación con promoción aún vigente.</summary>
public sealed record CotizacionRenovacionPromocional(string CodigoPlan, CicloFacturacion Ciclo, DateTime Inicio, DateTime Fin, string CodigoCupon, decimal Porcentaje, decimal Precio, decimal Descuento, decimal Total, DateTime FinCobertura);