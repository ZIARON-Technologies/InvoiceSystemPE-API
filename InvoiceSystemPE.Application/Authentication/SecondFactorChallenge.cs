using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Authentication;

/// <summary>Desafío temporal que se entrega después de una contraseña correcta cuando la cuenta tiene MFA.</summary>
/// <param name="Challenge">Identificador del desafío (no da acceso por sí solo).</param>
/// <param name="Expires">Vencimiento UTC del desafío.</param>
/// <param name="MaskedPhone">Celular verificado (solo sus últimos dígitos) si se puede usar de respaldo; si no, null.</param>
/// <param name="PhoneChannels">Canales disponibles para enviar un código a ese celular (vacío si no hay respaldo).</param>
public sealed record SecondFactorChallenge(Guid Challenge, DateTime Expires, string MaskedPhone = null, IReadOnlyList<VerificationChannel> PhoneChannels = null);