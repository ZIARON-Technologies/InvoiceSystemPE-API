namespace InvoiceSystemPE.Application.Seguridad;

/// <summary>Correo de la persona a la que se quieren administrar permisos de plataforma.</summary>
/// <param name="Correo">Correo de acceso exacto.</param>
public sealed record SolicitudBusquedaUsuarioPlataforma(string Correo);