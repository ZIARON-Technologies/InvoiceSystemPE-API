namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Datos mínimos para crear una orden externa sin datos de tarjeta.</summary>
public sealed record SolicitudOrdenPasarela(Guid OrdenId, decimal Importe, string Nombres, string Apellidos, string Correo, string Telefono, DateTime ExpiraEl);