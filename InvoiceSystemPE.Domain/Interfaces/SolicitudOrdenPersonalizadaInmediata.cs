namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Desglose confirmado por el titular al solicitar una orden inmediata.</summary>
public sealed record SolicitudOrdenPersonalizadaInmediata(int CuentaId, Guid PropuestaId, Guid UsuarioId, Guid Clave, DateTime ConsultadoEl, DateTime FinPeriodo, decimal PrecioCiclo, decimal Credito, decimal Costo, decimal Importe, DateTime VenceEl);