namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Datos de un destino para transferencias de la plataforma.</summary>
public sealed record SolicitudDestinoTransferencia(string CodigoEntidad, string Titular, string Moneda, string NumeroCuenta, string Cci);