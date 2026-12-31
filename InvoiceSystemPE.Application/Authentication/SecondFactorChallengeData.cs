using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Authentication;

/// <summary>Datos públicos del desafío previo a completar el segundo factor.</summary>
public sealed record SecondFactorChallengeData(bool RequiresSecondFactor, Guid Challenge, DateTime ExpiresAt, string MaskedPhone, IReadOnlyList<VerificationChannel> PhoneChannels);