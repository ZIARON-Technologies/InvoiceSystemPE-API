using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Domain.Models;

/// <summary>
/// Filtros de la lista de comprobantes. Todos son opcionales.
/// </summary>
/// <param name="DocumentType">Catálogo 01: 01 factura, 03 boleta…</param>
/// <param name="Status">Estado en SUNAT.</param>
/// <param name="From">Fecha de emisión desde (inclusive).</param>
/// <param name="Until">Fecha de emisión hasta (inclusive).</param>
/// <param name="Text">Serie-número (<c>F001-25</c>), número de documento o nombre del cliente. Una serie-número también
/// encuentra los documentos relacionados: las notas que modifican ese comprobante y el comprobante que modifica esa nota.</param>
/// <param name="State">Notas o anulación del comprobante.</param>
public sealed record DocumentFilter(
    string DocumentType = null,
    DocumentStatus? Status = null,
    DateOnly? From = null,
    DateOnly? Until = null,
    string Text = null,
    DocumentStateFilter? State = null);