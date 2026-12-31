namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Necesidades comerciales e identificador público de la cuenta solicitante.</summary>
public sealed record SolicitudPlanPersonalizadoPlataforma(Guid CuentaId, string Cuenta, SolicitudPlanPersonalizadoDetalle Solicitud, PropuestaPersonalizadaDetalle PropuestaVigente, string Estado);