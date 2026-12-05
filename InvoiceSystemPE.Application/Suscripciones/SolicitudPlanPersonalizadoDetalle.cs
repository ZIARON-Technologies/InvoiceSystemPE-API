namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Solicitud registrada; no implica oferta, contratación ni cobro.</summary>
public sealed record SolicitudPlanPersonalizadoDetalle(Guid Id, long Cursor, int Empresas, int Usuarios, int ComprobantesMensuales, bool RequiereApi, string Detalle, DateTime SolicitadoEl, DateTime? RetiradaEl, DateTime? CerradaEl, string MotivoCierre);