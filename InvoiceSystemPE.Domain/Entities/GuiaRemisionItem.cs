using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Bien o mercadería trasladada en una Guía de Remisión Electrónica.
/// </summary>
public class GuiaRemisionItem : EntidadAuditable, IPerteneceAEmpresa
{
    /// <summary>Identificador interno.</summary>
    public long Id { get; set; }

    /// <summary>Guía a la que pertenece el bien trasladado.</summary>
    public long GuiaRemisionId { get; set; }

    /// <summary>Empresa propietaria, para aplicar el aislamiento multiempresa.</summary>
    public int EmpresaId { get; set; }

    /// <summary>Orden de presentación dentro de la guía.</summary>
    public short Orden { get; set; }

    /// <summary>Código interno del producto, si existe.</summary>
    public string Codigo { get; set; }

    /// <summary>Descripción legal del bien trasladado.</summary>
    public string Descripcion { get; set; } = null!;

    /// <summary>Unidad de medida del catálogo 03.</summary>
    public string UnidadMedida { get; set; } = null!;

    /// <summary>Cantidad trasladada.</summary>
    public decimal Cantidad { get; set; }

    /// <summary>Guía a la que pertenece el ítem.</summary>
    public GuiaRemision GuiaRemision { get; set; } = null!;
}