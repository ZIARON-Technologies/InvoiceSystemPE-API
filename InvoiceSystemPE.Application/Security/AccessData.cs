namespace InvoiceSystemPE.Application.Security;

/// <summary>
/// Perfil y estado del acceso de un usuario a la empresa.
/// </summary>
/// <param name="PublicIdRole">Identificador público del perfil.</param>
/// <param name="Active">Indica si está activo.</param>
public sealed record AccessData(Guid PublicIdRole, bool Active);