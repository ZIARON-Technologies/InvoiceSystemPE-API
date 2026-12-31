namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Constancia de recepción sin divulgar la ruta privada ni afirmar que el pago está aprobado.</summary>
/// <param name="PublicId">Identificador del voucher.</param>
/// <param name="ReviewPending">Indica que el documento está pendiente de revisión.</param>
/// <param name="SentAt">Instante UTC de recepción.</param>
/// <param name="Approved">Resultado de la revisión, o nulo si está pendiente.</param>
/// <param name="ResolvedAt">Instante UTC de la decisión.</param>
/// <param name="ResolutionReason">Motivo registrado por el operador.</param>
/// <param name="DestinationId">Destino indicado para la transferencia.</param>
/// <param name="ActiveDestination">Estado actual del destino; un destino inactivo aún puede requerir revisión.</param>
public sealed record DetailVoucher(Guid PublicId, bool ReviewPending, DateTime SentAt, bool? Approved, DateTime? ResolvedAt, string ResolutionReason, Guid? DestinationId = null, bool? ActiveDestination = null);