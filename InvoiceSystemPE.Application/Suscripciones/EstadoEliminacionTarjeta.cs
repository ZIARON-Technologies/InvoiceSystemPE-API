namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Estado observado en el proveedor sin declarar que se haya eliminado la tarjeta.</summary>
public sealed record EstadoEliminacionTarjeta(bool ActivaEnProveedor, DateTime ConsultadoEl);