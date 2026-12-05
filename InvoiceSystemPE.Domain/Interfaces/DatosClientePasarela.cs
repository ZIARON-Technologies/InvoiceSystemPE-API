namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Datos de contacto que solicita la pasarela para crear al cliente.</summary>
public sealed record DatosClientePasarela(string Nombres, string Apellidos, string Correo, string Direccion, string Ciudad, string CodigoPais, string Telefono);