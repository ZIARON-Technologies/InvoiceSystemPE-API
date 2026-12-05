namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Necesidades comerciales estimadas y clave para evitar solicitudes duplicadas.</summary>
public sealed record SolicitudPlanPersonalizadoEntrada(Guid ClaveIdempotencia, int Empresas, int Usuarios, int ComprobantesMensuales, bool RequiereApi, string Detalle);