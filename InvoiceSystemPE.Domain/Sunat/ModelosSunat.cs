using System.Security.Cryptography.X509Certificates;

namespace InvoiceSystemPE.Domain.Sunat;

/// <summary>
/// Lo necesario para firmar y enviar los comprobantes de una empresa: el usuario SOL (secundario, con perfil de
/// emisor electrónico) y el certificado digital con su clave privada.
/// </summary>
/// <param name="UsuarioSol">Usuario SOL sin el RUC (por ejemplo <c>MODDATOS</c> en beta).</param>
/// <param name="ClaveSol">Clave del usuario SOL. No se registra en logs ni se guarda en la base de datos.</param>
/// <param name="Certificado">Certificado X.509 con clave privada RSA.</param>
public sealed record CredencialesSunat(string UsuarioSol, string ClaveSol, X509Certificate2 Certificado, bool LiberarCertificado = false) : IDisposable
{
    /// <summary>Evita incluir credenciales en representaciones textuales accidentales.</summary>
    public override string ToString()
    {
        return nameof(CredencialesSunat);
    }

    /// <summary>Libera el certificado cuando la instancia es propietaria de él.</summary>
    public void Dispose()
    {
        if (LiberarCertificado)
        {
            Certificado?.Dispose();
        }
    }
}

/// <summary>
/// XML ya firmado, listo para comprimir y enviar.
/// </summary>
/// <param name="NombreArchivo">Nombre sin extensión: <c>RUC-TT-SERIE-NUMERO</c> (por ejemplo <c>20123456789-01-F001-1</c>).</param>
/// <param name="Xml">Contenido del XML en UTF-8, sin BOM.</param>
/// <param name="Hash">
/// Valor del resumen de la firma (<c>ds:DigestValue</c>, en Base64). Es el "código hash" que va en la
/// representación impresa y en el código QR.
/// </param>
public sealed record DocumentoFirmado(string NombreArchivo, byte[] Xml, string Hash);

/// <summary>
/// Cómo terminó el envío de un comprobante a SUNAT.
/// </summary>
public enum ResultadoEnvio
{
    /// <summary>
    /// SUNAT lo aceptó sin observaciones (el CDR trae código 0).
    /// </summary>
    Aceptado = 1,

    /// <summary>
    /// SUNAT lo aceptó, pero con observaciones (códigos 4000 en adelante). Es válido.
    /// </summary>
    AceptadoConObservaciones,

    /// <summary>
    /// SUNAT lo rechazó (códigos 2000 a 3999). El número queda usado: hay que emitir otro comprobante corregido.
    /// </summary>
    Rechazado,

    /// <summary>
    /// SUNAT no lo recibió por un problema que hay que corregir antes de volver a enviarlo: usuario SOL, formato
    /// del archivo, etc. (códigos 0101 a 1999). Reintentar sin corregir daría el mismo error.
    /// </summary>
    NoRecibido,

    /// <summary>
    /// No hubo respuesta válida (sin conexión, tiempo agotado o servicio de SUNAT caído). Se reintenta solo.
    /// </summary>
    ErrorTemporal,
    /// <summary>SUNAT recibió el envío GRE y aún debe generar su CDR.</summary>
    EnProceso
}

/// <summary>
/// Una observación del CDR: el comprobante es válido, pero SUNAT advierte algo.
/// </summary>
/// <param name="Codigo">Código de SUNAT (4000 en adelante).</param>
/// <param name="Mensaje">Descripción de SUNAT.</param>
public sealed record ObservacionSunat(string Codigo, string Mensaje);

/// <summary>
/// Respuesta de SUNAT a un envío, ya interpretada.
/// </summary>
/// <param name="Resultado">Cómo terminó el envío.</param>
/// <param name="Codigo">Código de SUNAT (0 si fue aceptado); <c>null</c> si no hubo respuesta.</param>
/// <param name="Mensaje">Mensaje en lenguaje claro para el usuario final.</param>
/// <param name="MensajeSunat">Texto original de SUNAT (o del error de comunicación), para soporte.</param>
/// <param name="Observaciones">Observaciones del CDR (solo si fue aceptado con observaciones).</param>
/// <param name="Cdr">ZIP con la constancia de recepción (CDR) tal como la devolvió SUNAT, si la hubo.</param>
/// <param name="DuracionMs">Lo que tardó la llamada, en milisegundos.</param>
/// <param name="EnlaceQr">Guía de remisión: enlace de consulta que SUNAT incluye en el CDR para el QR.</param>
public sealed record RespuestaSunat(
    ResultadoEnvio Resultado,
    string Codigo,
    string Mensaje,
    string MensajeSunat,
    IReadOnlyList<ObservacionSunat> Observaciones,
    byte[] Cdr,
    int DuracionMs,
    string EnlaceQr = null);

/// <summary>
/// Respuesta de envío o consulta de un lote RA/RC.
/// </summary>
public sealed record RespuestaLoteSunat(
    ResultadoEnvio Resultado,
    string Ticket,
    string Codigo,
    string Mensaje,
    byte[] Cdr,
    int DuracionMs);