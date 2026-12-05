namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Datos de un destino bancario administrado por la plataforma.</summary>
public sealed record DestinoTransferenciaDetalle(Guid IdPublico, string CodigoEntidad, string Entidad, string Titular, string Moneda, string NumeroCuenta, string Cci, bool Activo);