namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Persona con sus permisos de plataforma vigentes, para administrarlos.</summary>
/// <param name="UsuarioId">Identificador público del usuario.</param>
/// <param name="Nombre">Nombre para mostrar.</param>
/// <param name="Correo">Correo de acceso.</param>
/// <param name="Activo">Indica si la persona puede iniciar sesión.</param>
/// <param name="MfaHabilitado">Indica si tiene la verificación en dos pasos activa (requisito para recibir permisos).</param>
/// <param name="Permisos">Permisos vigentes con su vencimiento.</param>
public sealed record UsuarioPermisosPlataforma(Guid UsuarioId, string Nombre, string Correo, bool Activo, bool MfaHabilitado, IReadOnlyList<PermisoPlataformaAsignado> Permisos);

/// <summary>Permiso de plataforma vigente.</summary>
/// <param name="Codigo">Código del permiso.</param>
/// <param name="ExpiraEl">Vencimiento UTC; nulo si no vence.</param>
public sealed record PermisoPlataformaAsignado(string Codigo, DateTime? ExpiraEl);