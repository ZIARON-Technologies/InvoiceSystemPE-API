namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Condiciones del catálogo para administración de plataforma.</summary>
public sealed record CommercialPlanDetail(string Code, string Name, string Description, decimal MonthlyPrice, decimal AnnualPrice, int? MaxCompanies, int? MaxUsers, int? MaxMonthlyDocuments, bool AllowsApi, bool Active, DateTime? Version, IReadOnlyList<string> Benefits, IReadOnlyList<PlanTranslationDetail> Translations);