namespace InvoiceSystemPE.Application.Security;

/// <summary>
/// Acceso restablecido por un administrador: contraseña temporal nueva (se muestra una sola vez y se cambia al
/// entrar). Si la persona tenía verificación en dos pasos, quedó desactivada.
/// </summary>
/// <param name="TemporaryPassword">Contraseña temporal.</param>
/// <param name="DeactivatedVerification">Tenía verificación en dos pasos y se desactivó.</param>
public sealed record ResetAccess(string TemporaryPassword, bool DeactivatedVerification);