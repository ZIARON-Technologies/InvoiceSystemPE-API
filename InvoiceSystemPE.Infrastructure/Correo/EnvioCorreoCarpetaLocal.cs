using InvoiceSystemPE.Common;
using Microsoft.Extensions.Logging;
using System.Text;

namespace InvoiceSystemPE.Infrastructure.Correo;

/// <summary>
/// Solo desarrollo: guarda cada correo como archivos en una carpeta local (HTML para abrirlo en el navegador, texto y
/// adjuntos) para revisar plantillas y probar los flujos completos sin proveedor. La carpeta puede contener códigos y
/// enlaces de prueba: no se usa fuera de Development (<see cref="OpcionesEnvioCorreo.Crear"/> lo impide).
/// </summary>
public sealed class EnvioCorreoCarpetaLocal(OpcionesEnvioCorreo opciones, TimeProvider reloj, ILogger<EnvioCorreoCarpetaLocal> logger) : IEnvioCorreo
{
    /// <inheritdoc />
    public bool Disponible => true;

    /// <inheritdoc />
    public async Task EnviarAsync(CorreoSaliente correo, CancellationToken cancellationToken = default)
    {
        var carpeta = Path.GetFullPath(opciones.CarpetaLocalEfectiva);
        var nombre = $"{reloj.GetUtcNow():yyyyMMdd-HHmmss-fff}-{correo.Plantilla}";
        var destino = Path.Combine(carpeta, nombre);
        Directory.CreateDirectory(destino);

        var remitente = string.IsNullOrWhiteSpace(opciones.Remitente) ? opciones.NombreRemitente : $"{opciones.NombreRemitente} <{opciones.Remitente}>";
        var encabezado = $"De: {remitente}\r\nPara: {correo.Destinatario}\r\nAsunto: {correo.Asunto}\r\n\r\n";
        await File.WriteAllTextAsync(Path.Combine(destino, "mensaje.html"), correo.Html, Encoding.UTF8, cancellationToken);
        await File.WriteAllTextAsync(Path.Combine(destino, "mensaje.txt"), encabezado + correo.Texto, Encoding.UTF8, cancellationToken);
        foreach (var adjunto in correo.Adjuntos)
        {
            await File.WriteAllBytesAsync(Path.Combine(destino, Path.GetFileName(adjunto.NombreArchivo)), adjunto.Contenido, cancellationToken);
        }

        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation(AppResponseMessages.TechnicalLogs.Message021, correo.Plantilla, destino);
        }
    }
}