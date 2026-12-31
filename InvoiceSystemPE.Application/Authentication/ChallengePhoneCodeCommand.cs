using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Authentication;

/// <summary>Pedido de un código al celular verificado durante el segundo paso.</summary>
/// <param name="Challenge">Desafío recibido al validar la contraseña.</param>
/// <param name="Channel">Mensaje de texto, llamada o WhatsApp.</param>
public sealed record ChallengePhoneCodeCommand(Guid Challenge, VerificationChannel Channel);