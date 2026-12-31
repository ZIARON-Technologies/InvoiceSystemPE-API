namespace InvoiceSystemPE.Common.Enums;

/// <summary>
/// Desde dónde se creó el comprobante.
/// </summary>
public enum DocumentSource : byte
{
    /// <summary>
    /// Emitido desde el panel web.
    /// </summary>
    Panel = 1,
    /// <summary>
    /// Emitido por la API pública.
    /// </summary>
    Api = 2
}