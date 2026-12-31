namespace InvoiceSystemPE.Domain.Models;

/// <summary>Datos mínimos para crear una orden externa sin datos de tarjeta.</summary>
public sealed record GatewayOrderRequest(Guid OrderId, decimal Amount, string Names, string Surnames, string Email, string Phone, DateTime ExpiresAt);