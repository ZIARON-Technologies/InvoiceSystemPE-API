using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Datos mínimos de un intento que requiere seguimiento, sin credenciales ni datos de tarjeta.</summary>
public sealed record IntentoPendienteDetalle(Guid IntentoId, Guid OrdenId, Guid CuentaId, string Cuenta, MedioIntentoPago Medio, EstadoIntentoPago Estado, decimal Importe, DateTime CreadoEl, DateTime ExpiraEl, bool TieneReferencia);