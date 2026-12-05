namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Condiciones iniciales de un cupón; las fechas deben expresarse en UTC.</summary>
public sealed record SolicitudCuponPromocional(string Codigo, decimal Porcentaje, DateTime VigenteDesde, DateTime? VigenteHasta, int? DuracionDias, int? DuracionMeses, int? MaxUsos, string CodigoPlan, Guid? CuentaIdPublico);