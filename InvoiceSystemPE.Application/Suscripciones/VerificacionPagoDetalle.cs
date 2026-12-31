namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Constancia de consulta al proveedor y estado de aplicación a la suscripción.</summary>
/// <param name="IdPublico">Identificador público de la verificación.</param>
/// <param name="Importe">Importe verificado.</param>
/// <param name="Moneda">Moneda verificada.</param>
/// <param name="VerificadoEl">Instante UTC de la verificación.</param>
/// <param name="PendienteAplicacion">Indica que falta aplicar el pago al plan.</param>
/// <param name="Inicio">Inicio UTC del período activado, si se pudo aplicar.</param>
/// <param name="Fin">Fin UTC exclusivo del período activado, si se pudo aplicar.</param>
/// <param name="RevisionRequerida">Indica que una incidencia posterior requiere revisión.</param>
/// <param name="ImporteDevuelto">Mayor importe devuelto informado por el proveedor.</param>
/// <param name="DisputaDetectada">Indica que se detectó una disputa.</param>
/// <param name="ReversionDetectada">Indica que se revirtió la captura o el pago.</param>
public sealed record VerificacionPagoDetalle(Guid IdPublico, decimal Importe, string Moneda, DateTime VerificadoEl, bool PendienteAplicacion, DateTime? Inicio, DateTime? Fin, bool RevisionRequerida, decimal ImporteDevuelto, bool DisputaDetectada, bool ReversionDetectada);