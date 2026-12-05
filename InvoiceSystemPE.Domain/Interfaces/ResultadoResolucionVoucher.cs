namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Resultado de una decisión administrativa sobre una transferencia.</summary>
public enum ResultadoResolucionVoucher
{
    /// <summary>La decisión y sus efectos se registraron.</summary>
    Resuelto,

    /// <summary>No existe el voucher.</summary>
    NoEncontrado,

    /// <summary>La revisión o la suscripción cambiaron, o la referencia ya se utilizó.</summary>
    Conflicto
}