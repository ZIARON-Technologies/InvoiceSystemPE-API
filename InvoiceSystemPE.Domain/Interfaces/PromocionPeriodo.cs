namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Condiciones de una promoción aplicada y fecha original de su cobertura.</summary>
public sealed record PromocionPeriodo(string Codigo, decimal Porcentaje, int? DuracionDias, int? DuracionMeses, DateTime InicioUtc);