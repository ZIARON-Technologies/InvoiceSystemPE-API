namespace InvoiceSystemPE.Domain.Models;

/// <summary>Permiso de plataforma vigente.</summary>
/// <param name="Code">Código del permiso.</param>
/// <param name="ExpiresAt">Vencimiento UTC; nulo si no vence.</param>
public sealed record AssignedPlatformPermission(string Code, DateTime? ExpiresAt);