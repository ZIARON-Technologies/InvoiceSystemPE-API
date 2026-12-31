namespace InvoiceSystemPE.Domain.Models;

/// <summary>Datos de una notificación de Izipay cuya firma ya se comprobó.</summary>
/// <param name="Code">Código de respuesta (<c>00</c> = autorizado).</param>
/// <param name="Transaction">Identificador de la transacción generado por el comercio.</param>
/// <param name="OrderNumber">Número de orden enviado al pedir la sesión.</param>
/// <param name="Currency">Moneda.</param>
/// <param name="Amount">Importe.</param>
public sealed record IzipayNotification(string Code, string Transaction, string OrderNumber, string Currency, decimal Amount);