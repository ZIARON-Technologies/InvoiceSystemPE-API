namespace InvoiceSystemPE.Application.Authentication;

/// <summary>
/// Sesión abierta. <see cref="RefreshToken"/> lo pone la API en una cookie HttpOnly y nunca va en el cuerpo
/// de la respuesta. <see cref="CompaniesTotal"/>: empresas a las que tiene acceso el usuario; si son varias y
/// <see cref="Company"/> es null, el frontend le pide elegir con cuál trabajar.
/// </summary>
public sealed record Session(
    string AccessToken,
    DateTime AccessTokenExpires,
    string RefreshToken,
    DateTime RefreshTokenExpires,
    SessionUser User,
    SessionCompany Company,
    int CompaniesTotal);