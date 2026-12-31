namespace InvoiceSystemPE.Application.Security;

/// <summary>Correo de la persona a la que se quieren administrar permisos de plataforma.</summary>
/// <param name="Email">Correo de acceso exacto.</param>
public sealed record PlatformUserSearchRequest(string Email);