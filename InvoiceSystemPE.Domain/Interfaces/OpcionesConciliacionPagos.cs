namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Conciliación de intentos de pago (sección <c>Pagos:Conciliacion</c>). El plazo de gracia es una decisión comercial:
/// mientras valga 0, plataforma no puede cerrar intentos y estos siguen bloqueando nuevos pagos de la cuenta.
/// </summary>
public sealed class OpcionesConciliacionPagos
{
    /// <summary>Sección de configuración.</summary>
    public const string Seccion = "Pagos:Conciliacion";

    /// <summary>
    /// Horas que deben pasar desde el último momento en que pudo cobrarse un intento (vencimiento de la orden o de la
    /// sesión) antes de poder cerrarlo sin cobro. 0 = cierre deshabilitado.
    /// </summary>
    public int HorasGraciaCierre { get; set; }
}