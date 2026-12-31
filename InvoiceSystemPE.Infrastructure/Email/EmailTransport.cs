namespace InvoiceSystemPE.Infrastructure.Email;

/// <summary>Medio por el que salen los correos.</summary>
public enum EmailTransport
{
    /// <summary>No se envía nada (sin proveedor). Los flujos que dependen del correo no generan códigos ni enlaces.</summary>
    Disabled = 0,

    /// <summary>
    /// Solo desarrollo: cada correo se guarda como archivo (.html, .txt y adjuntos) en <see cref="EmailSubmissionOptions.LocalFolder"/>
    /// para revisar plantillas y probar los flujos sin proveedor. Nunca se permite fuera de Development.
    /// </summary>
    LocalFolder = 1,

    /// <summary>
    /// Azure Communication Services (Email). Requiere <see cref="EmailSubmissionOptions.Sender"/> de un dominio verificado
    /// y <see cref="AzureEmailOptions.Endpoint"/> o <see cref="AzureEmailOptions.ConnectionString"/>.
    /// </summary>
    Azure = 2
}