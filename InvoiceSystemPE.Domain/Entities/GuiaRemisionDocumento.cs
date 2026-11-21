using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Documento relacionado a una Guía de Remisión Electrónica (catálogo 61): factura, boleta, otra guía, etc.
/// </summary>
public class GuiaRemisionDocumento : EntidadAuditable, IPerteneceAEmpresa
{
    /// <summary>Identificador interno.</summary>
    public long Id { get; set; }

    /// <summary>Guía a la que pertenece.</summary>
    public long GuiaRemisionId { get; set; }

    /// <summary>Empresa propietaria, para aplicar el aislamiento multiempresa.</summary>
    public int EmpresaId { get; set; }

    /// <summary>Orden de presentación.</summary>
    public short Orden { get; set; }

    /// <summary>Catálogo 61: tipo de documento relacionado.</summary>
    public string TipoDocumento { get; set; } = null!;

    /// <summary>Serie y número (por ejemplo F001-123).</summary>
    public string Numero { get; set; } = null!;

    /// <summary>RUC de quien emitió el documento (obligatorio para comprobantes y guías).</summary>
    public string RucEmisor { get; set; }

    /// <summary>Guía a la que pertenece.</summary>
    public GuiaRemision GuiaRemision { get; set; } = null!;
}