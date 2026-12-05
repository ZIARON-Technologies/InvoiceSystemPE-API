namespace InvoiceSystemPE.Common.Seguridad;

/// <summary>Resultado de la acción registrada en la auditoría.</summary>
public static class ResultadosAuditoria
{
    /// <summary>La acción se realizó.</summary>
    public const string Exito = "exito";

    /// <summary>La acción fue rechazada por falta de permiso o autenticación.</summary>
    public const string Denegado = "denegado";

    /// <summary>La acción se intentó y falló.</summary>
    public const string Fallido = "fallido";

    /// <summary>Valores admitidos, para validar filtros.</summary>
    public static readonly IReadOnlyList<string> Todos = [Exito, Denegado, Fallido];
}