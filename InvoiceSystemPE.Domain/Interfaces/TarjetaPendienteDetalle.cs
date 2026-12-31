using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Datos mínimos de una tarjeta cuyo registro o eliminación requiere seguimiento.</summary>
public sealed record TarjetaPendienteDetalle(Guid TarjetaId, Guid CuentaId, string Cuenta, EstadoTarjetaPago Estado, DateTime CreadoEl, DateTime? EliminacionSolicitadaEl, bool TieneReferenciaCliente, bool TieneReferenciaTarjeta);