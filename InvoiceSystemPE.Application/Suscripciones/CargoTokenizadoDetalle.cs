using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Estado de un cargo tokenizado y, cuando existe, su comprobación de pago.</summary>
/// <param name="IdPublico">Identificador del intento.</param>
/// <param name="Estado">Estado del intento, que por sí solo no confirma el pago.</param>
/// <param name="Pago">Pago verificado, cuando existe.</param>
public sealed record CargoTokenizadoDetalle(Guid IdPublico, EstadoIntentoPago Estado, VerificacionPagoDetalle Pago);