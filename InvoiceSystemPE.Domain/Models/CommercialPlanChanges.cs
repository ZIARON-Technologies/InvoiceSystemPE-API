namespace InvoiceSystemPE.Domain.Models;

/// <summary>Condiciones del catálogo que se desean actualizar y versión observada.</summary>
public sealed record CommercialPlanChanges(string Name, string Description, decimal MonthlyPrice, decimal AnnualPrice, int? MaxCompanies, int? MaxUsers, int? MaxMonthlyDocuments, bool AllowsApi, bool Active, DateTime? ExpectedVersion);