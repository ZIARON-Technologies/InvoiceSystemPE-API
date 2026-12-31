using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Pago verificado y su estado operativo, sin referencias de la pasarela.</summary>
public sealed record PagoCuentaPlataformaDetalle(Guid PagoId, Guid OrdenId, MedioIntentoPago Medio, decimal Importe, string Moneda, DateTime VerificadoEl, bool PeriodoAplicado, long CentimosDevueltos, bool DisputaDetectada, bool ReversionDetectada, bool RevisionRequerida);