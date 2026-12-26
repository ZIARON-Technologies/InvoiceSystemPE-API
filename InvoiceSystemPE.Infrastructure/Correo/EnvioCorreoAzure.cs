using Azure;
using Azure.Communication.Email;
using Azure.Identity;
using InvoiceSystemPE.Common;
using Microsoft.Extensions.Logging;

namespace InvoiceSystemPE.Infrastructure.Correo;

/// <summary>
/// Envía los correos con Azure Communication Services (Email). El remitente (<see cref="OpcionesEnvioCorreo.Remitente"/>)
/// debe pertenecer a un dominio verificado en el recurso; el nombre visible se configura en ese remitente.
/// </summary>
/// <remarks>
/// Se espera solo a que el servicio acepte el mensaje (<see cref="WaitUntil.Started"/>), no a la entrega: así crear la
/// cuenta o pedir un código no tarda lo que tarda el correo en llegar. Un rechazo del servicio lanza la excepción.
/// </remarks>
public sealed class EnvioCorreoAzure(EmailClient cliente, OpcionesEnvioCorreo opciones, ILogger<EnvioCorreoAzure> logger) : IEnvioCorreo
{
    /// <inheritdoc />
    public bool Disponible => true;

    /// <inheritdoc />
    public async Task EnviarAsync(CorreoSaliente correo, CancellationToken cancellationToken = default)
    {
        var operacion = await cliente.SendAsync(WaitUntil.Started, CrearMensaje(correo, opciones.Remitente), cancellationToken);
        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation(AppResponseMessages.TechnicalLogs.Message054, correo.Plantilla, operacion.Id);
        }
    }

    /// <summary>Convierte el correo armado al mensaje del servicio (HTML, texto plano y adjuntos).</summary>
    /// <param name="correo">Correo armado con su plantilla.</param>
    /// <param name="remitente">Dirección remitente verificada.</param>
    /// <returns>El mensaje listo para enviar.</returns>
    public static EmailMessage CrearMensaje(CorreoSaliente correo, string remitente)
    {
        var contenido = new EmailContent(correo.Asunto) { Html = correo.Html, PlainText = correo.Texto };
        var mensaje = new EmailMessage(remitente, correo.Destinatario, contenido);
        foreach (var adjunto in correo.Adjuntos)
        {
            mensaje.Attachments.Add(new EmailAttachment(Path.GetFileName(adjunto.NombreArchivo), adjunto.TipoContenido, BinaryData.FromBytes(adjunto.Contenido)));
        }

        return mensaje;
    }

    /// <summary>
    /// Crea el cliente: con la cadena de conexión si está configurada (User Secrets o Key Vault) o, si no, con el
    /// endpoint y la identidad de Azure (identidad administrada en Azure; tu sesión de Azure CLI o Visual Studio en local).
    /// </summary>
    /// <param name="azure">Opciones de Azure Communication Services.</param>
    /// <returns>El cliente de correo.</returns>
    public static EmailClient CrearCliente(OpcionesCorreoAzure azure)
    {
        ArgumentNullException.ThrowIfNull(azure);
        return string.IsNullOrWhiteSpace(azure.CadenaConexion)
            ? new EmailClient(new Uri(azure.Endpoint), new DefaultAzureCredential())
            : new EmailClient(azure.CadenaConexion);
    }
}