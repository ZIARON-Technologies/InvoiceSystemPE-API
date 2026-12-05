using InvoiceSystemPE.Application.Webhooks;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Sunat;
using Microsoft.Extensions.Logging;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

namespace InvoiceSystemPE.Application.Comprobantes;

/// <summary>
/// Envía a SUNAT los comprobantes ya firmados y guarda su resultado. Lo usan la API y el Worker.
/// </summary>
public interface IEnvioComprobantes
{
    /// <summary>
    /// Envía el comprobante y actualiza su estado, su mensaje y su constancia. Devuelve la respuesta de SUNAT, o
    /// <c>null</c> si el comprobante no existe, ya no está por enviar, u otro proceso lo está enviando en este momento.
    /// </summary>
    /// <param name="idPublico">Comprobante a enviar.</param>
    /// <param name="manual">
    /// Si lo pidió una persona ("Reenviar"): también envía los que quedaron con error sin reintento automático.
    /// </param>
    /// <param name="cancellationToken">Cancela la espera de SUNAT.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<RespuestaSunat> EnviarAsync(Guid idPublico, bool manual = false, CancellationToken cancellationToken = default);
}

/// <inheritdoc />
/// <remarks>
/// Pasos:
/// <list type="number">
/// <item>Marca el comprobante como "Enviado" y suma un intento. Si otro proceso lo cambió a la vez (control de
/// concurrencia con <c>RowVersion</c>), se detiene: así la API y el Worker nunca lo envían dos veces.</item>
/// <item>Obtiene las credenciales de la empresa y el XML firmado (si el archivo no está, lo vuelve a generar: sale
/// idéntico).</item>
/// <item>Envía y guarda el CDR, el estado, el mensaje y una línea en la bitácora <see cref="EnvioSunat"/>.</item>
/// <item>Si fue un error temporal, programa el siguiente intento con espera creciente
/// (<see cref="OpcionesEmision.MinutosEntreIntentos"/>).</item>
/// </list>
/// </remarks>
[SuppressMessage("SonarAnalyzer.CSharp", "S107", Justification = "Constructor receives cohesive authentication dependencies through dependency injection.")]
public sealed class EnvioComprobantes(
    IRepositorioComprobantes comprobantes,
    ICredencialesSunat credenciales,
    IGeneradorXml generador,
    IServicioSunat sunat,
    IAlmacenamientoArchivos almacenamiento,
    OpcionesEmision opciones,
    TimeProvider reloj,
    ILogger<EnvioComprobantes> logger,
    IPublicadorWebhooks webhooks) : IEnvioComprobantes
{

    /// <summary>
    /// Define el valor constante LargoMensaje.
    /// </summary>
    private const int LargoMensaje = 1000;

    /// <summary>
    /// Almacena el estado asociado a Json.
    /// </summary>
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// Estados desde los que se puede enviar: pendiente, con error o con el envío interrumpido.
    /// </summary>
    private static readonly EstadoComprobante[] PorEnviar = [EstadoComprobante.PendienteEnvio, EstadoComprobante.ErrorEnvio, EstadoComprobante.Enviado];

    /// <inheritdoc />
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="manual">Valor de entrada 'manual'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<RespuestaSunat> EnviarAsync(Guid idPublico, bool manual = false, CancellationToken cancellationToken = default)
    {
        var comprobante = await comprobantes.ObtenerParaEnviarAsync(idPublico, cancellationToken);
        if (comprobante is null || !PorEnviar.Contains(comprobante.Estado)
            || (!manual && comprobante.Estado == EstadoComprobante.ErrorEnvio && comprobante.ProximoIntento is null))
        {
            return null;
        }

        var empresa = comprobante.Empresa;

        // 1. Se "toma" el comprobante. Si otro proceso lo tomó primero, RowVersion ya cambió y no se guarda nada.
        comprobante.Estado = EstadoComprobante.Enviado;
        comprobante.FechaEnvio = reloj.GetUtcNow().UtcDateTime;
        comprobante.IntentosEnvio++;
        comprobante.ProximoIntento = null;
        if (!await comprobantes.GuardarCambiosAsync(cancellationToken))
        {
            if (logger.IsEnabled(LogLevel.Information))
            {
                logger.LogInformation("El comprobante {Comprobante} ya lo está enviando otro proceso.", idPublico);
            }
            return null;
        }

        // 2. Credenciales y XML firmado.
        using var acceso = await credenciales.ObtenerAsync(empresa, cancellationToken);
        if (acceso is null)
        {
            var sinCredenciales = new RespuestaSunat(ResultadoEnvio.NoRecibido, null,
                "Falta configurar el certificado digital y el usuario SOL de la empresa para enviar a SUNAT.", null, [], null, 0);
            await RegistrarAsync(comprobante, sinCredenciales, cancellationToken);
            return sinCredenciales;
        }

        var documento = await ObtenerXmlAsync(comprobante, empresa, acceso, cancellationToken);

        // 3. Envío.
        var respuesta = await sunat.EnviarComprobanteAsync(empresa, documento, acceso, cancellationToken);
        // 1033 significa que SUNAT ya registró el comprobante, normalmente tras perderse la respuesta anterior.
        // En producción se consulta el CDR en vez de reenviarlo y duplicar el intento.
        if (respuesta.Codigo == "1033")
        {
            respuesta = await sunat.ConsultarCdrAsync(empresa, documento, acceso, cancellationToken);
        }
        if (respuesta.Cdr is not null)
        {
            // Si no se puede guardar el CDR, igual se registra lo que respondió SUNAT (el estado es lo importante).
            var rutaCdr = ArchivosComprobante.RutaCdr(comprobante, empresa.Ruc);
            try
            {
                await almacenamiento.GuardarAsync(rutaCdr, respuesta.Cdr, cancellationToken);
                comprobante.RutaCdr = rutaCdr;
            }
            catch (IOException ex)
            {
                logger.LogError(ex, "No se pudo guardar el CDR de {Archivo}.", documento.NombreArchivo);
            }
        }

        await RegistrarAsync(comprobante, respuesta, cancellationToken);
        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("Comprobante {Archivo}: {Resultado} {Codigo} en {Duracion} ms.",
                documento.NombreArchivo, respuesta.Resultado, respuesta.Codigo, respuesta.DuracionMs);
        }

        return respuesta;
    }

    /// <summary>
    /// Lee el XML firmado del almacenamiento. Si no está (por ejemplo, falló el guardado después de emitir), lo vuelve
    /// a generar con los datos guardados: el contenido y el hash salen iguales.
    /// </summary>
    /// <param name="comprobante">Valor de entrada 'comprobante'.</param>
    /// <param name="empresa">Valor de entrada 'empresa'.</param>
    /// <param name="acceso">Valor de entrada 'acceso'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task<DocumentoFirmado> ObtenerXmlAsync(Comprobante comprobante, Empresa empresa, CredencialesSunat acceso, CancellationToken cancellationToken)
    {
        var nombre = ArchivosComprobante.Nombre(comprobante, empresa.Ruc);
        var ruta = comprobante.RutaXml ?? ArchivosComprobante.RutaXml(comprobante, empresa.Ruc);
        var guardado = await almacenamiento.LeerAsync(ruta, cancellationToken);
        if (guardado is not null)
        {
            return new DocumentoFirmado(nombre, guardado, comprobante.CodigoHash ?? string.Empty);
        }

        logger.LogWarning("No se encontró el XML de {Archivo}; se vuelve a generar.", nombre);
        var documento = generador.GenerarFirmado(comprobante, empresa, acceso.Certificado);
        await almacenamiento.GuardarAsync(ruta, documento.Xml, cancellationToken);
        comprobante.RutaXml = ruta;
        comprobante.CodigoHash ??= documento.Hash;

        return documento;
    }

    /// <summary>
    /// Pasa la respuesta al comprobante, programa el reintento si corresponde y escribe la bitácora.
    /// </summary>
    /// <param name="comprobante">Valor de entrada 'comprobante'.</param>
    /// <param name="respuesta">Valor de entrada 'respuesta'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task RegistrarAsync(Comprobante comprobante, RespuestaSunat respuesta, CancellationToken cancellationToken)
    {
        var ahora = reloj.GetUtcNow().UtcDateTime;
        comprobante.SunatCodigo = respuesta.Codigo;
        comprobante.SunatMensaje = Recortar(respuesta.Mensaje);
        comprobante.ProximoIntento = null;

        switch (respuesta.Resultado)
        {
            case ResultadoEnvio.Aceptado:
            case ResultadoEnvio.AceptadoConObservaciones:
                comprobante.Estado = respuesta.Resultado == ResultadoEnvio.Aceptado
                    ? EstadoComprobante.Aceptado
                    : EstadoComprobante.AceptadoConObservaciones;
                comprobante.FechaRespuesta = ahora;
                comprobante.SunatObservaciones = respuesta.Observaciones.Count == 0 ? null : JsonSerializer.Serialize(respuesta.Observaciones, Json);
                break;

            case ResultadoEnvio.Rechazado:
                comprobante.Estado = EstadoComprobante.Rechazado;
                comprobante.FechaRespuesta = ahora;
                break;

            case ResultadoEnvio.NoRecibido:
                // Hay que corregir algo (credenciales, datos): reintentar sin cambios daría el mismo error.
                comprobante.Estado = EstadoComprobante.ErrorEnvio;
                break;

            default:
                comprobante.Estado = EstadoComprobante.ErrorEnvio;
                if (comprobante.IntentosEnvio < opciones.IntentosMaximos)
                {
                    comprobante.ProximoIntento = ahora + opciones.EsperaAntesDe(comprobante.IntentosEnvio);
                }
                else
                {
                    comprobante.SunatMensaje = Recortar($"{respuesta.Mensaje} Se agotaron los reintentos automáticos: usa \"Reenviar\" cuando SUNAT esté disponible.");
                }

                break;
        }

        comprobantes.RegistrarEnvio(new EnvioSunat
        {
            EmpresaId = comprobante.EmpresaId,
            ComprobanteId = comprobante.Id,
            Operacion = OperacionSunat.SendBill,
            Fecha = ahora,
            Exitoso = respuesta.Resultado is ResultadoEnvio.Aceptado or ResultadoEnvio.AceptadoConObservaciones or ResultadoEnvio.Rechazado,
            Codigo = respuesta.Codigo,
            Mensaje = Recortar(respuesta.MensajeSunat ?? respuesta.Mensaje),
            DuracionMs = respuesta.DuracionMs
        });

        if (!await comprobantes.GuardarCambiosAsync(cancellationToken))
        {
            logger.LogWarning("No se pudo guardar la respuesta de SUNAT del comprobante {Comprobante}: otro proceso lo modificó.", comprobante.IdPublico);
        }

        await webhooks.PublicarEstadoComprobanteAsync(comprobante.EmpresaId, comprobante.IdPublico, comprobante.Estado.ToString(), comprobante.SunatCodigo, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="texto">Texto que se utilizará en la operación.</param>
    /// <returns>El resultado de la operación.</returns>
    private static string Recortar(string texto)
    {
        return texto is null || texto.Length <= LargoMensaje ? texto : texto[..(LargoMensaje - 1)] + "…";
    }
}