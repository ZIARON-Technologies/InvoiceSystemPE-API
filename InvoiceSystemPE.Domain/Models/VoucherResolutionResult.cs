namespace InvoiceSystemPE.Domain.Models;

/// <summary>Resultado de una decisión administrativa sobre una transferencia.</summary>
public enum VoucherResolutionResult
{
    /// <summary>La decisión y sus efectos se registraron.</summary>
    Resolved,

    /// <summary>No existe el voucher.</summary>
    NotFound,

    /// <summary>La revisión o la suscripción cambiaron, o la referencia ya se utilizó.</summary>
    Conflict
}