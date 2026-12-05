using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Propuesta comercial y aceptación; no representa una contratación ni un pago.</summary>
public sealed record PropuestaPersonalizadaDetalle(Guid Id, int Version, string CodigoPlanBase, string NombrePlanBase, decimal Precio, string Moneda, CicloFacturacion Ciclo, int? MaxEmpresas, int? MaxUsuarios, int? MaxComprobantes, bool PermiteApi, string Condiciones, DateTime VenceEl, DateTime CreadoEl, DateTime? AceptadoEl, DateTime? ReemplazadaEl, decimal? PrecioRenovacion);