using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Detalle de una intención de contratación aún sin pago.</summary>
/// <param name="IdPublico">Identificador público de la solicitud.</param>
/// <param name="CodigoPlan">Código del plan registrado.</param>
/// <param name="NombrePlan">Nombre del plan registrado.</param>
/// <param name="Ciclo">Ciclo solicitado.</param>
/// <param name="Importe">Importe registrado en soles.</param>
/// <param name="CreadoEl">Instante UTC de creación.</param>
/// <param name="MaxEmpresas">Límite de empresas de la orden, o nulo si no tiene límite.</param>
/// <param name="MaxUsuarios">Límite de usuarios de la orden, o nulo si no tiene límite.</param>
/// <param name="MaxComprobantesMes">Límite mensual de comprobantes de la orden, o nulo si no tiene límite.</param>
/// <param name="PermiteApi">Indica si la orden incluye acceso a la API pública.</param>
/// <param name="CambioAlFinalizar">Momento del cambio, o nulo para una contratación inicial.</param>
/// <param name="InicioPropuesto">Inicio propuesto del período.</param>
/// <param name="FinPropuesto">Fin propuesto del período.</param>
/// <param name="CreditoPropuesto">Crédito estimado de la suscripción actual.</param>
/// <param name="CostoPropuesto">Costo estimado del plan de destino.</param>
/// <param name="CotizacionVenceEl">Vencimiento UTC de la cotización de cambio.</param>
/// <param name="PrecioPeriodoPropuesto">Precio completo del período de destino.</param>
/// <param name="DescuentoPromocional">Descuento de la promoción, independiente del crédito.</param>
/// <param name="DePropuesta">Indica si la orden proviene de una propuesta de plan a medida.</param>
public sealed record OrdenContratacionDetalle(Guid IdPublico, string CodigoPlan, string NombrePlan, CicloFacturacion Ciclo, decimal Importe, DateTime CreadoEl, int? MaxEmpresas, int? MaxUsuarios, int? MaxComprobantesMes, bool PermiteApi, bool? CambioAlFinalizar = null, DateTime? InicioPropuesto = null, DateTime? FinPropuesto = null, decimal? CreditoPropuesto = null, decimal? CostoPropuesto = null, DateTime? CotizacionVenceEl = null, decimal? PrecioPeriodoPropuesto = null, decimal? DescuentoPromocional = null, bool DePropuesta = false);