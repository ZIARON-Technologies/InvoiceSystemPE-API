namespace InvoiceSystemPE.Infrastructure.Email;

/// <summary>Conexión con Azure Communication Services (sección <c>Email:Azure</c>).</summary>
public sealed class AzureEmailOptions
{
    /// <summary>
    /// Endpoint del recurso Communication Services (por ejemplo, <c>https://&lt;recurso&gt;.communication.azure.com</c>).
    /// Con él se entra con la identidad de Azure, sin secretos. No es secreto.
    /// </summary>
    public string Endpoint { get; init; } = string.Empty;

    /// <summary>
    /// Cadena de conexión del recurso (incluye la clave de acceso). SECRETA: solo en User Secrets o Key Vault, nunca en
    /// appsettings. Si está, tiene prioridad sobre <see cref="Endpoint"/>.
    /// </summary>
    public string ConnectionString { get; init; } = string.Empty;
}