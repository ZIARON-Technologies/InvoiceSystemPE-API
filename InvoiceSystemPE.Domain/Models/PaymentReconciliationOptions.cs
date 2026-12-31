namespace InvoiceSystemPE.Domain.Models;

/// <summary>
/// Conciliación de intentos de pago (sección <c>Payments:Reconciliation</c>). El plazo de gracia es una decisión comercial:
/// mientras valga 0, plataforma no puede cerrar intentos y estos siguen bloqueando nuevos pagos de la cuenta.
/// </summary>
public sealed class PaymentReconciliationOptions
{
    /// <summary>Sección de configuración.</summary>
    public const string Section = "Payments:Reconciliation";

    /// <summary>
    /// Horas que deben pasar desde el último momento en que pudo cobrarse un intento (vencimiento de la orden o de la
    /// sesión) antes de poder cerrarlo sin cobro. 0 = cierre deshabilitado.
    /// </summary>
    public int ClosingGraceHours { get; set; }
}