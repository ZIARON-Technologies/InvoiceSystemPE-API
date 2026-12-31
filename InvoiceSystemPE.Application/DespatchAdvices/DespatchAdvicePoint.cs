namespace InvoiceSystemPE.Application.DespatchAdvices;

/// <summary>Punto de partida o de llegada.</summary>
/// <param name="Ubigeo">Ubigeo INEI de 6 dígitos.</param>
/// <param name="Address">Dirección completa y detallada.</param>
/// <param name="EstablishmentCode">Código de establecimiento SUNAT (4 dígitos; 0000 es el domicilio fiscal). Solo para el motivo 04.</param>
public sealed record DespatchAdvicePoint(string Ubigeo, string Address, string EstablishmentCode = null);