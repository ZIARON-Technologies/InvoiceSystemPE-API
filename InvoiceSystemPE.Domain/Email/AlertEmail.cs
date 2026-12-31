namespace InvoiceSystemPE.Domain.Email;

/// <summary>Alerta del sistema para quien administra la empresa (por ejemplo, certificado por vencer).</summary>
/// <param name="Recipient">Correo de destino.</param>
/// <param name="Name">Nombre con el que se saluda.</param>
/// <param name="Title">Título de la alerta.</param>
/// <param name="Message">Detalle en lenguaje claro.</param>
/// <param name="Path">Ruta de la aplicación a la que lleva el botón (por ejemplo, /empresa/certificado); vacía si no hay.</param>
public sealed record AlertEmail(string Recipient, string Name, string Title, string Message, string Path) : EmailMessage(Recipient, Name);