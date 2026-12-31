namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Datos administrativos de un cupón; todavía no acredita una redención.</summary>
public sealed record CuponPromocionalDetalle(Guid IdPublico, string Codigo, decimal Porcentaje, DateTime VigenteDesde, DateTime? VigenteHasta, int? DuracionDias, int? DuracionMeses, int? MaxUsos, string CodigoPlan, Guid? CuentaIdPublico, bool Activo, DateTime CreadoEl);