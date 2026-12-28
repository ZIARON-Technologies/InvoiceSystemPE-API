using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Domain.Correo;

/// <summary>
/// Mensaje transaccional. Cada tipo concreto tiene su propia plantilla (asunto, versión HTML y versión de texto); la
/// infraestructura la elige por el tipo, así que agregar un mensaje nuevo no cambia <see cref="Interfaces.IServicioCorreo"/>.
/// </summary>
/// <param name="Destinatario">Correo de destino.</param>
/// <param name="Nombre">Nombre con el que se saluda.</param>
public abstract record MensajeCorreo(string Destinatario, string Nombre);

/// <summary>Enlace para confirmar el correo de la cuenta.</summary>
/// <param name="Destinatario">Correo de destino.</param>
/// <param name="Nombre">Nombre con el que se saluda.</param>
/// <param name="Token">Token de un solo uso (viaja en el fragmento del enlace).</param>
/// <param name="MinutosVigencia">Minutos que vale el enlace.</param>
public sealed record CorreoConfirmacion(string Destinatario, string Nombre, string Token, int MinutosVigencia) : MensajeCorreo(Destinatario, Nombre);

/// <summary>Enlace para crear una contraseña nueva.</summary>
/// <param name="Destinatario">Correo de destino.</param>
/// <param name="Nombre">Nombre con el que se saluda.</param>
/// <param name="Token">Token de un solo uso (viaja en el fragmento del enlace).</param>
/// <param name="MinutosVigencia">Minutos que vale el enlace.</param>
public sealed record CorreoRestablecimientoClave(string Destinatario, string Nombre, string Token, int MinutosVigencia) : MensajeCorreo(Destinatario, Nombre);

/// <summary>Invitación a una persona sin cuenta: enlace para crear su contraseña y entrar a la empresa.</summary>
/// <param name="Destinatario">Correo de destino.</param>
/// <param name="Nombre">Nombre con el que se saluda.</param>
/// <param name="Empresa">Razón social de la empresa a la que se le da acceso.</param>
/// <param name="Invitador">Nombre de quien la invita.</param>
/// <param name="Token">Token de un solo uso (viaja en el fragmento del enlace).</param>
/// <param name="MinutosVigencia">Minutos que vale el enlace.</param>
public sealed record CorreoInvitacion(string Destinatario, string Nombre, string Empresa, string Invitador, string Token, int MinutosVigencia) : MensajeCorreo(Destinatario, Nombre);

/// <summary>Código corto de 6 dígitos (confirmar el correo o recuperar la contraseña).</summary>
/// <param name="Destinatario">Correo de destino.</param>
/// <param name="Nombre">Nombre con el que se saluda.</param>
/// <param name="Proposito">Para qué sirve el código.</param>
/// <param name="Codigo">El código, que se muestra en el correo.</param>
/// <param name="MinutosVigencia">Minutos que vale el código.</param>
public sealed record CorreoCodigo(string Destinatario, string Nombre, PropositoCodigoVerificacion Proposito, string Codigo, int MinutosVigencia) : MensajeCorreo(Destinatario, Nombre);

/// <summary>Aviso de un cambio de seguridad de la cuenta.</summary>
/// <param name="Destinatario">Correo de destino.</param>
/// <param name="Nombre">Nombre con el que se saluda.</param>
/// <param name="Tipo">Qué cambió.</param>
/// <param name="FechaUtc">Cuándo ocurrió (UTC; la plantilla lo muestra en hora de Perú).</param>
/// <param name="Ip">IP desde la que ocurrió, si se conoce.</param>
/// <param name="Navegador">Navegador o equipo, si se conoce.</param>
public sealed record CorreoAvisoSeguridad(string Destinatario, string Nombre, TipoAvisoSeguridad Tipo, DateTime FechaUtc, string Ip, string Navegador) : MensajeCorreo(Destinatario, Nombre);

/// <summary>Comprobante electrónico enviado al cliente, con el PDF y el XML adjuntos.</summary>
/// <param name="Destinatario">Correo del cliente.</param>
/// <param name="Nombre">Nombre o razón social del cliente.</param>
/// <param name="Emisor">Razón social de la empresa que emite.</param>
/// <param name="RucEmisor">RUC de la empresa que emite.</param>
/// <param name="TipoComprobante">Nombre del comprobante (por ejemplo, "Factura electrónica").</param>
/// <param name="SerieNumero">Serie y número (por ejemplo, F001-00000122).</param>
/// <param name="FechaEmision">Fecha de emisión.</param>
/// <param name="Moneda">Código de moneda (PEN, USD).</param>
/// <param name="Total">Importe total.</param>
/// <param name="Adjuntos">Archivos adjuntos (PDF y XML).</param>
public sealed record CorreoComprobante(
    string Destinatario,
    string Nombre,
    string Emisor,
    string RucEmisor,
    string TipoComprobante,
    string SerieNumero,
    DateOnly FechaEmision,
    string Moneda,
    decimal Total,
    IReadOnlyList<AdjuntoCorreo> Adjuntos) : MensajeCorreo(Destinatario, Nombre);

/// <summary>Alerta del sistema para quien administra la empresa (por ejemplo, certificado por vencer).</summary>
/// <param name="Destinatario">Correo de destino.</param>
/// <param name="Nombre">Nombre con el que se saluda.</param>
/// <param name="Titulo">Título de la alerta.</param>
/// <param name="Mensaje">Detalle en lenguaje claro.</param>
/// <param name="Ruta">Ruta de la aplicación a la que lleva el botón (por ejemplo, /empresa/certificado); vacía si no hay.</param>
public sealed record CorreoAlerta(string Destinatario, string Nombre, string Titulo, string Mensaje, string Ruta) : MensajeCorreo(Destinatario, Nombre);

/// <summary>Archivo adjunto.</summary>
/// <param name="NombreArchivo">Nombre con extensión.</param>
/// <param name="TipoContenido">Tipo MIME.</param>
/// <param name="Contenido">Bytes del archivo.</param>
public sealed record AdjuntoCorreo(string NombreArchivo, string TipoContenido, byte[] Contenido);