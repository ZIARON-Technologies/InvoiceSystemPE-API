namespace InvoiceSystemPE.Application.Authentication;

/// <summary>Token renovado tras confirmar nuevamente la identidad.</summary>
public sealed record ReauthenticatedToken(string AccessToken, DateTime AccessTokenExpires);