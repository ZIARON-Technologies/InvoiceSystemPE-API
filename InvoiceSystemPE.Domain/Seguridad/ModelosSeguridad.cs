namespace InvoiceSystemPE.Domain.Seguridad;

/// <summary>
/// Acceso de un usuario a una empresa, listo para la sesión: su perfil y los permisos que le da.
/// </summary>
public sealed record AccesoEmpresa(int EmpresaId, Guid IdPublico, string Ruc, string RazonSocial, string Perfil, IReadOnlyList<string> Permisos)
{
    /// <summary>Es el propietario de la cuenta dueña de la empresa (el único que ve y paga el plan).</summary>
    public bool EsPropietario { get; init; }

    /// <summary>La empresa tiene una serie activa y el certificado digital y el usuario SOL configurados.</summary>
    public bool ConfiguracionCompleta { get; init; }
}

/// <summary>
/// Una página de empresas del usuario y el total de coincidencias.
/// </summary>
public sealed record PaginaEmpresas(IReadOnlyList<AccesoEmpresa> Items, int Total);

/// <summary>
/// Token de acceso firmado (JWT) y su vencimiento en UTC.
/// </summary>
public sealed record TokenAcceso(string Token, DateTime Expira);