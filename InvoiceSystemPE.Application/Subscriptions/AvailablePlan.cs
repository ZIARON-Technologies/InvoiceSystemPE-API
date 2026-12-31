namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>
/// Plan del catálogo comercial, con los textos en el idioma pedido.
/// </summary>
/// <param name="Code">Código.</param>
/// <param name="Name">Nombre.</param>
/// <param name="Description">Descripción.</param>
/// <param name="MonthlyPrice">Precio mensual en soles.</param>
/// <param name="AnnualPrice">Precio anual en soles.</param>
/// <param name="Recommended">Indica si es el plan recomendado.</param>
/// <param name="MaxCompanies">Empresas permitidas (sin límite si es nulo).</param>
/// <param name="MaxUsers">Usuarios permitidos (sin límite si es nulo).</param>
/// <param name="MaxMonthlyDocuments">Comprobantes permitidos por mes (sin límite si es nulo).</param>
/// <param name="AllowsApi">Indica si el plan permite usar la API pública.</param>
/// <param name="Benefits">Beneficios del plan, en orden.</param>
public sealed record AvailablePlan(string Code, string Name, string Description, decimal MonthlyPrice, decimal AnnualPrice, bool Recommended, int? MaxCompanies, int? MaxUsers, int? MaxMonthlyDocuments, bool AllowsApi, IReadOnlyList<string> Benefits);