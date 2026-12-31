using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>
/// Estado del plan de la cuenta: límites, consumo y vigencia.
/// </summary>
/// <param name="Code">Código.</param>
/// <param name="Name">Nombre.</param>
/// <param name="Status">Estado.</param>
/// <param name="TestEnd">Fin del período de prueba (UTC).</param>
/// <param name="EndDate">Fin del período pagado (UTC).</param>
/// <param name="MaxCompanies">Empresas permitidas (sin límite si es nulo).</param>
/// <param name="MaxUsers">Usuarios permitidos (sin límite si es nulo).</param>
/// <param name="MaxMonthlyDocuments">Comprobantes permitidos por mes (sin límite si es nulo).</param>
/// <param name="AllowsApi">Indica si el plan permite usar la API pública.</param>
/// <param name="UsedCompanies">Empresas usadas.</param>
/// <param name="UsedUsers">Usuarios usados.</param>
/// <param name="UsedMonthDocuments">Comprobantes emitidos en el mes.</param>
/// <param name="DocumentTestLimit">Comprobantes permitidos durante la prueba.</param>
/// <param name="UsedTestDocuments">Comprobantes emitidos durante la prueba.</param>
/// <param name="Cycle">Ciclo de facturación (mensual o anual).</param>
/// <param name="Custom">Indica si es un plan a medida.</param>
public sealed record PlanStatus(string Code, string Name, SubscriptionStatus Status, DateTime? TestEnd, DateTime? EndDate, int? MaxCompanies, int? MaxUsers, int? MaxMonthlyDocuments, bool AllowsApi, int UsedCompanies, int UsedUsers, int UsedMonthDocuments, int? DocumentTestLimit, int? UsedTestDocuments, BillingCycle? Cycle = null, bool Custom = false);