using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Detalle de una intención de contratación aún sin pago.</summary>
/// <param name="PublicId">Identificador público de la solicitud.</param>
/// <param name="PlanCode">Código del plan registrado.</param>
/// <param name="PlanName">Nombre del plan registrado.</param>
/// <param name="Cycle">Ciclo solicitado.</param>
/// <param name="Amount">Importe registrado en soles.</param>
/// <param name="CreatedAt">Instante UTC de creación.</param>
/// <param name="MaxCompanies">Límite de empresas de la orden, o nulo si no tiene límite.</param>
/// <param name="MaxUsers">Límite de usuarios de la orden, o nulo si no tiene límite.</param>
/// <param name="MaxMonthlyDocuments">Límite mensual de comprobantes de la orden, o nulo si no tiene límite.</param>
/// <param name="AllowsApi">Indica si la orden incluye acceso a la API pública.</param>
/// <param name="ChangeOnFinish">Momento del cambio, o nulo para una contratación inicial.</param>
/// <param name="ProposedStart">Inicio propuesto del período.</param>
/// <param name="ProposedEnd">Fin propuesto del período.</param>
/// <param name="ProposedCredit">Crédito estimado de la suscripción actual.</param>
/// <param name="ProposedCost">Costo estimado del plan de destino.</param>
/// <param name="QuoteExpiresAt">Vencimiento UTC de la cotización de cambio.</param>
/// <param name="ProposedPeriodPrice">Precio completo del período de destino.</param>
/// <param name="PromoDiscount">Descuento de la promoción, independiente del crédito.</param>
/// <param name="ProposalOf">Indica si la orden proviene de una propuesta de plan a medida.</param>
public sealed record SubscriptionOrderDetail(Guid PublicId, string PlanCode, string PlanName, BillingCycle Cycle, decimal Amount, DateTime CreatedAt, int? MaxCompanies, int? MaxUsers, int? MaxMonthlyDocuments, bool AllowsApi, bool? ChangeOnFinish = null, DateTime? ProposedStart = null, DateTime? ProposedEnd = null, decimal? ProposedCredit = null, decimal? ProposedCost = null, DateTime? QuoteExpiresAt = null, decimal? ProposedPeriodPrice = null, decimal? PromoDiscount = null, bool ProposalOf = false);