using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Simulación del primer período; no reserva el cupón ni garantiza el precio.</summary>
public sealed record CotizacionCupon(string CodigoPlan, string NombrePlan, CicloFacturacion Ciclo, string CodigoCupon, decimal Porcentaje, decimal PrecioPeriodo, decimal Descuento, decimal Total, DateTime InicioReferencial, DateTime FinReferencial, DateTime FinCoberturaReferencial, bool EsReferencial);