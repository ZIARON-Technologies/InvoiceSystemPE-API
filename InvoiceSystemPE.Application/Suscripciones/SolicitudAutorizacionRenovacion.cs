using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Condiciones de renovación aceptadas por el titular.</summary>
public sealed record SolicitudAutorizacionRenovacion(Guid TarjetaId, string CodigoPlan, CicloFacturacion Ciclo, decimal ImporteMaximo, string Moneda, string VersionCondiciones, bool AceptaCondiciones, string HuellaCondiciones = null);