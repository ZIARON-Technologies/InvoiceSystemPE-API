using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Condiciones comerciales propuestas para una solicitud.</summary>
public sealed record PropuestaPersonalizadaEntrada(decimal Precio, string Moneda, CicloFacturacion Ciclo, int? MaxEmpresas, int? MaxUsuarios, int? MaxComprobantes, bool PermiteApi, string Condiciones, DateTime VenceEl, string CodigoPlanBase, decimal? PrecioRenovacion = null);