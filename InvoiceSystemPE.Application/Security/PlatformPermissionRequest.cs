namespace InvoiceSystemPE.Application.Security;

/// <summary>Solicitud de asignación o revocación de un permiso global.</summary>
/// <param name="Code">Capacidad de plataforma que se administra.</param>
/// <param name="Active">Indica si se concede o revoca.</param>
/// <param name="ExpiresAt">Vencimiento UTC opcional para una concesión.</param>
/// <param name="Reason">Motivo operativo de la modificación.</param>
public sealed record PlatformPermissionRequest(string Code, bool? Active, DateTime? ExpiresAt, string Reason);