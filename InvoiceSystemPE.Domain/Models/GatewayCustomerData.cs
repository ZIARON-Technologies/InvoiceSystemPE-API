namespace InvoiceSystemPE.Domain.Models;

/// <summary>Datos de contacto que solicita la pasarela para crear al cliente.</summary>
public sealed record GatewayCustomerData(string Names, string Surnames, string Email, string Address, string City, string CountryCode, string Phone);