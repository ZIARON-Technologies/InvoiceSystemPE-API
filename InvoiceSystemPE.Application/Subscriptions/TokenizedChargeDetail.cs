using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Estado de un cargo tokenizado y, cuando existe, su comprobación de pago.</summary>
/// <param name="PublicId">Identificador del intento.</param>
/// <param name="Status">Estado del intento, que por sí solo no confirma el pago.</param>
/// <param name="Payment">Pago verificado, cuando existe.</param>
public sealed record TokenizedChargeDetail(Guid PublicId, PaymentAttemptStatus Status, PaymentVerificationDetail Payment);