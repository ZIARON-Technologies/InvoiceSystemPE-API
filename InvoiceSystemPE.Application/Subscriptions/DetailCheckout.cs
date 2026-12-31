using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Estado de preparación del checkout; no confirma un pago.</summary>
/// <param name="PublicId">Identificador público del intento.</param>
/// <param name="Status">Estado de preparación.</param>
/// <param name="ProviderReference">Orden de prueba asignada por el proveedor, si se pudo verificar.</param>
/// <param name="PublicKey">Clave pública de prueba para el checkout, solo cuando está preparado.</param>
/// <param name="ExpiresAt">Vencimiento UTC de la orden externa.</param>
public sealed record DetailCheckout(Guid PublicId, PaymentAttemptStatus Status, string ProviderReference, string PublicKey, DateTime ExpiresAt);