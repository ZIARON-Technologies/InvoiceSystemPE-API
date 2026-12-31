namespace InvoiceSystemPE.Common.Security;

/// <summary>Resultado de la acción registrada en la auditoría.</summary>
public static class AuditResults
{
    /// <summary>La acción se realizó.</summary>
    public const string Success = "success";

    /// <summary>La acción fue rechazada por falta de permiso o autenticación.</summary>
    public const string Denied = "denied";

    /// <summary>La acción se intentó y falló.</summary>
    public const string Failed = "failed";

    /// <summary>Valores admitidos, para validar filtros.</summary>
    public static readonly IReadOnlyList<string> All = [Success, Denied, Failed];
}