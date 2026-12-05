namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Condiciones del catálogo para administración de plataforma.</summary>
public sealed record PlanComercialDetalle(string Codigo, string Nombre, string Descripcion, decimal PrecioMensual, decimal PrecioAnual, int? MaxEmpresas, int? MaxUsuarios, int? MaxComprobantesMes, bool PermiteApi, bool Activo, DateTime? Version, IReadOnlyList<string> Beneficios);