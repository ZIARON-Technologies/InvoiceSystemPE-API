namespace InvoiceSystemPE.Application.Authentication;

/// <summary>
/// Empresa activa, el perfil del usuario en ella y los permisos que le da.
/// </summary>
public sealed record SessionCompany(Guid PublicId, string Ruc, string LegalName, string Role, IReadOnlyList<string> Permissions)
{
    /// <summary>Es el propietario de la cuenta dueña de la empresa (el único que ve y paga el plan).</summary>
    public bool IsOwner { get; init; }

    /// <summary>La configuración inicial está completa: la empresa tiene una serie activa y el certificado digital y el usuario SOL configurados.</summary>
    public bool CompleteSettings { get; init; }
}