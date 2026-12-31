using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Authentication;

/// <summary>Pedido de un código al celular.</summary>
/// <param name="Channel">Mensaje de texto, llamada o WhatsApp.</param>
public sealed record PhoneCodeRequest(VerificationChannel Channel);