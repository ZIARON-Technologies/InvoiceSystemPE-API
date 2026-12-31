namespace InvoiceSystemPE.Application.Authentication;

/// <summary>
/// Datos del cliente (navegador) que abre la sesión; se guardan con el token de refresco.
/// </summary>
public sealed record SessionClient(string Ip, string Browser);