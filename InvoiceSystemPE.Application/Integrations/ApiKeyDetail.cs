using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Application.Integrations;

/// <summary>
/// Datos de una API key para el panel (nunca la clave completa).
/// </summary>
/// <param name="PublicId">Identificador público.</param>
/// <param name="Name">Nombre.</param>
/// <param name="Prefix">Prefijo visible de la API key (para reconocerla sin mostrarla completa).</param>
/// <param name="Environment">Ambiente de SUNAT de la API key (pruebas o producción).</param>
/// <param name="Expires">Fecha (UTC) en que vence.</param>
/// <param name="LastUsedAt">Último uso (UTC).</param>
/// <param name="Revoked">Indica si fue revocada.</param>
/// <param name="CreatedAt">Fecha de creación (UTC).</param>
/// <param name="AllowsQuery">Indica si la API key puede consultar comprobantes.</param>
/// <param name="AllowsIssuance">Indica si la API key puede emitir comprobantes.</param>
public sealed record ApiKeyDetail(Guid PublicId, string Name, string Prefix, ApiKeyEnvironment Environment, DateTime? Expires, DateTime? LastUsedAt, bool Revoked, DateTime CreatedAt, bool AllowsQuery, bool AllowsIssuance);