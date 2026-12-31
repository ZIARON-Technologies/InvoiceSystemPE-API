using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Estado de preparación del checkout; no confirma un pago.</summary>
/// <param name="IdPublico">Identificador público del intento.</param>
/// <param name="Estado">Estado de preparación.</param>
/// <param name="ReferenciaProveedor">Orden de prueba asignada por el proveedor, si se pudo verificar.</param>
/// <param name="ClavePublica">Clave pública de prueba para el checkout, solo cuando está preparado.</param>
/// <param name="ExpiraEl">Vencimiento UTC de la orden externa.</param>
public sealed record CheckoutDetalle(Guid IdPublico, EstadoIntentoPago Estado, string ReferenciaProveedor, string ClavePublica, DateTime ExpiraEl);