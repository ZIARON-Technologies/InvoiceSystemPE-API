namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Constancia de consulta al proveedor y estado de aplicación a la suscripción.</summary>
/// <param name="PublicId">Identificador público de la verificación.</param>
/// <param name="Amount">Importe verificado.</param>
/// <param name="Currency">Moneda verificada.</param>
/// <param name="VerifiedAt">Instante UTC de la verificación.</param>
/// <param name="ApplicationPending">Indica que falta aplicar el pago al plan.</param>
/// <param name="Start">Inicio UTC del período activado, si se pudo aplicar.</param>
/// <param name="End">Fin UTC exclusivo del período activado, si se pudo aplicar.</param>
/// <param name="RequiredReview">Indica que una incidencia posterior requiere revisión.</param>
/// <param name="ReturnedAmount">Mayor importe devuelto informado por el proveedor.</param>
/// <param name="DisputeDetected">Indica que se detectó una disputa.</param>
/// <param name="ReversalDetected">Indica que se revirtió la captura o el pago.</param>
public sealed record PaymentVerificationDetail(Guid PublicId, decimal Amount, string Currency, DateTime VerifiedAt, bool ApplicationPending, DateTime? Start, DateTime? End, bool RequiredReview, decimal ReturnedAmount, bool DisputeDetected, bool ReversalDetected);