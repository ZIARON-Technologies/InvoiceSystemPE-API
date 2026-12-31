namespace InvoiceSystemPE.Domain.Models;

/// <summary>Persona con sus permisos de plataforma vigentes, para administrarlos.</summary>
/// <param name="UserId">Identificador público del usuario.</param>
/// <param name="Name">Nombre para mostrar.</param>
/// <param name="Email">Correo de acceso.</param>
/// <param name="Active">Indica si la persona puede iniciar sesión.</param>
/// <param name="MfaEnabled">Indica si tiene la verificación en dos pasos activa (requisito para recibir permisos).</param>
/// <param name="Permissions">Permisos vigentes con su vencimiento.</param>
public sealed record PlatformPermissionUser(Guid UserId, string Name, string Email, bool Active, bool MfaEnabled, IReadOnlyList<AssignedPlatformPermission> Permissions);