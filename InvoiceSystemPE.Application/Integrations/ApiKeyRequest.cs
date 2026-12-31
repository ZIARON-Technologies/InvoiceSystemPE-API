using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Application.Integrations;

/// <summary>
/// Datos para crear una API key.
/// </summary>
/// <param name="Name">Nombre.</param>
/// <param name="Environment">Ambiente de SUNAT de la API key (pruebas o producción).</param>
/// <param name="Expires">Fecha (UTC) en que vence.</param>
/// <param name="AllowsQuery">Indica si la API key puede consultar comprobantes.</param>
/// <param name="AllowsIssuance">Indica si la API key puede emitir comprobantes.</param>
public sealed record ApiKeyRequest(string Name, ApiKeyEnvironment Environment, DateTime? Expires, bool AllowsQuery = false, bool AllowsIssuance = false);