using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Condiciones aceptadas; la ejecución automática todavía no está disponible.</summary>
public sealed record AutorizacionRenovacionDetalle(Guid Id, Guid TarjetaId, string CodigoPlan, CicloFacturacion Ciclo, decimal ImporteMaximo, string Moneda, string VersionCondiciones, DateTime AceptadoEl, bool CobroAutomaticoDisponible, string TextoCondiciones, string HuellaCondiciones, string UrlCondiciones);