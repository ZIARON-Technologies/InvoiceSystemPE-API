namespace InvoiceSystemPE.Application.Authentication;

/// <summary>Datos de la sesión expuestos al cliente; el token de refresco solo se usa para la cookie.</summary>
public sealed record SessionData(string AccessToken, DateTime ExpiresAt, SessionUser User, SessionCompany Company, int CompaniesTotal)
{
    /// <summary>Token reservado para la cookie segura.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string RefreshToken { get; init; }

    /// <summary>Vencimiento del token reservado para la cookie segura.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public DateTime RefreshTokenExpires { get; init; }
}