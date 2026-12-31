namespace InvoiceSystemPE.Domain.Security;

/// <summary>
/// Acceso de un usuario a una empresa, listo para la sesión: su perfil y los permisos que le da.
/// </summary>
public sealed record CompanyAccess(int CompanyId, Guid PublicId, string Ruc, string LegalName, string Role, IReadOnlyList<string> Permissions)
{
    /// <summary>Es el propietario de la cuenta dueña de la empresa (el único que ve y paga el plan).</summary>
    public bool IsOwner { get; init; }

    /// <summary>La empresa tiene una serie activa y el certificado digital y el usuario SOL configurados.</summary>
    public bool CompleteSettings { get; init; }
}