using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>Filtros y paginación para consultar comprobantes de la empresa activa.</summary>
public sealed class DocumentQueryParams
{
    /// <summary>Tipo de comprobante, por ejemplo 01 o 03.</summary>
    public string DocumentType { get; set; }

    /// <summary>Estado del comprobante en SUNAT.</summary>
    public DocumentStatus? Status { get; set; }

    /// <summary>Fecha inicial de emisión.</summary>
    public DateOnly? From { get; set; }

    /// <summary>Fecha final de emisión.</summary>
    public DateOnly? Until { get; set; }

    /// <summary>Serie, número, documento o nombre del cliente.</summary>
    public string Search { get; set; }

    /// <summary>Notas o anulación del comprobante (WithCreditNote, WithDebitNote, VoidingInProcess, RejectedVoiding).</summary>
    public DocumentStateFilter? State { get; set; }

    /// <summary>Número de página desde uno.</summary>
    public int Page { get; set; } = 1;

    /// <summary>Cantidad máxima de resultados por página.</summary>
    public int Size { get; set; } = 20;
}