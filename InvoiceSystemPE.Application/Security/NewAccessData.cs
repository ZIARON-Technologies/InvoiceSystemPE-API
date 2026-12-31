namespace InvoiceSystemPE.Application.Security;

/// <summary>
/// Correo de la persona; nombres y apellidos solo si todavía no tiene cuenta.
/// </summary>
public sealed record NewAccessData(string Email, string Names, string PaternalSurname, string MaternalSurname, Guid PublicIdRole);