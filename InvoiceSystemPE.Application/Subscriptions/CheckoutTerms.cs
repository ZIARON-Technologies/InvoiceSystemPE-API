using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Condiciones de la orden que el propietario confirma antes de preparar el pago.</summary>
/// <param name="PlanCode">Código del plan.</param>
/// <param name="Cycle">Ciclo contratado.</param>
/// <param name="Amount">Importe en soles.</param>
/// <param name="MaxCompanies">Límite de empresas, o nulo si no tiene límite.</param>
/// <param name="MaxUsers">Límite de usuarios, o nulo si no tiene límite.</param>
/// <param name="MaxMonthlyDocuments">Límite mensual de comprobantes, o nulo si no tiene límite.</param>
/// <param name="AllowsApi">Indica si se incluye la API pública.</param>
/// <param name="Coupon">Desglose promocional cuando la orden utiliza un cupón.</param>
public sealed record CheckoutTerms(string PlanCode, BillingCycle Cycle, decimal Amount, int? MaxCompanies, int? MaxUsers, int? MaxMonthlyDocuments, bool AllowsApi, CouponTerms Coupon = null);