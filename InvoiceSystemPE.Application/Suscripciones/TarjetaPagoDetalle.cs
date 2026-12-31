using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Datos visibles y estado de una tarjeta tokenizada.</summary>
public sealed record TarjetaPagoDetalle(Guid Id, EstadoTarjetaPago Estado, string Marca, string UltimosCuatro, DateTime AceptadoEl, bool EliminacionPendiente, bool EliminadaEnProveedor);