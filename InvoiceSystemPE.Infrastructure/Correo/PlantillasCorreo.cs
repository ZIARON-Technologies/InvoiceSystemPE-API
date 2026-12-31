using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Correo;
using InvoiceSystemPE.Domain.Sunat;
using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Reflection;
using System.Text.RegularExpressions;

namespace InvoiceSystemPE.Infrastructure.Correo;

/// <summary>
/// Arma cada correo con su plantilla (carpeta <c>Correo/Plantillas</c>, incrustada en el ensamblado): un archivo
/// <c>.html</c> y uno <c>.txt</c> por operación, dentro del diseño común <c>base</c>. Los marcadores <c>{{campo}}</c>
/// se reemplazan escapando el HTML; nunca se inserta texto del usuario sin escapar.
/// </summary>
public sealed partial class PlantillasCorreo(OpcionesEnvioCorreo opciones) : IPlantillasCorreo
{
    private static readonly ConcurrentDictionary<string, string> Cache = new();
    private static readonly CultureInfo Peru = CultureInfo.GetCultureInfo("es-PE");

    /// <summary>Campo de las plantillas con los minutos de vigencia del enlace o código.</summary>
    private const string CampoMinutos = "minutos";

    /// <summary>Campo de las plantillas con el enlace de la acción.</summary>
    private const string CampoEnlace = "enlace";

    /// <summary>Mensajes del catálogo utilizados en las plantillas de correo.</summary>
    private static readonly Dictionary<string, string> MensajesPlantilla = new(StringComparer.Ordinal)
    {
        ["msgVerificationTitle"] = AppResponseMessages.EmailContent.Message005,
        ["msgVerificationIntro"] = AppResponseMessages.EmailBody.VerificationIntro,
        ["msgVerificationExpiry"] = AppResponseMessages.EmailBody.VerificationExpiry,
        ["msgVerificationSafety"] = AppResponseMessages.EmailBody.VerificationSafety,
        ["msgConfirmationTitle"] = AppResponseMessages.EmailContent.Message001,
        ["msgRecoveryTitle"] = AppResponseMessages.EmailContent.Message003,
        ["msgConfirmationIntro"] = AppResponseMessages.EmailBody.ConfirmationIntro,
        ["msgConfirmationButton"] = AppResponseMessages.EmailBody.ConfirmationButton,
        ["msgLinkExpiryHtml"] = AppResponseMessages.EmailBody.LinkExpiryHtml,
        ["msgConfirmationLinkText"] = AppResponseMessages.EmailBody.ConfirmationLinkText,
        ["msgConfirmationSafety"] = AppResponseMessages.EmailBody.ConfirmationSafety,
        ["msgRecoveryIntroHtml"] = AppResponseMessages.EmailBody.RecoveryIntroHtml,
        ["msgRecoveryIntroText"] = AppResponseMessages.EmailBody.RecoveryIntroText,
        ["msgRecoveryButton"] = AppResponseMessages.EmailBody.RecoveryButton,
        ["msgRecoveryLinkText"] = AppResponseMessages.EmailBody.RecoveryLinkText,
        ["msgRecoverySafety"] = AppResponseMessages.EmailBody.RecoverySafety,
        ["msgInvitationTitle"] = AppResponseMessages.EmailBody.InvitationTitle,
        ["msgInvitationIntro"] = AppResponseMessages.EmailBody.InvitationIntro,
        ["msgInvitationButton"] = AppResponseMessages.EmailBody.InvitationButton,
        ["msgInvitationLinkText"] = AppResponseMessages.EmailBody.InvitationLinkText,
        ["msgInvitationSafety"] = AppResponseMessages.EmailBody.InvitationSafety,
        ["msgSecurityAdviceHtml"] = AppResponseMessages.EmailBody.SecurityAdviceHtml,
        ["msgSecurityAdviceText"] = AppResponseMessages.EmailBody.SecurityAdviceText,
        ["msgSecurityButton"] = AppResponseMessages.EmailBody.SecurityButton,
        ["msgVoucherIntro"] = AppResponseMessages.EmailBody.VoucherIntro,
        ["msgVoucherAdvice"] = AppResponseMessages.EmailBody.VoucherAdvice,
        ["msgAutomatedNotice"] = AppResponseMessages.EmailBody.AutomatedNotice,
        ["msgProductNotice"] = AppResponseMessages.EmailBody.ProductNotice,
        ["msgBrandTagline"] = AppResponseMessages.EmailBody.BrandTagline,
        ["msgAlertGreeting"] = AppResponseMessages.EmailBody.AlertGreeting,
        ["msgSecurityGreeting"] = AppResponseMessages.EmailBody.SecurityGreeting,
        ["msgIssueDateLabel"] = AppResponseMessages.EmailBody.IssueDateLabel,
        ["msgDateLabel"] = AppResponseMessages.EmailBody.DateLabel,
        ["msgOriginLabel"] = AppResponseMessages.EmailBody.OriginLabel,
        ["msgPeruTime"] = AppResponseMessages.EmailBody.PeruTime,
        ["msgIssuerLabel"] = AppResponseMessages.EmailBody.IssuerLabel,
        ["msgVoucherLabel"] = AppResponseMessages.EmailBody.VoucherLabel,
        ["msgTotalLabel"] = AppResponseMessages.EmailBody.TotalLabel,
    };

    /// <summary>Nombre de la empresa que firma el producto (el de <c>Directory.Build.props</c>).</summary>
    private static readonly string Empresa = typeof(PlantillasCorreo).Assembly.GetCustomAttribute<AssemblyCompanyAttribute>()?.Company ?? string.Empty;

    /// <summary>Arma el correo listo para enviar.</summary>
    /// <param name="mensaje">Mensaje con sus datos.</param>
    /// <returns>Asunto, HTML, texto y adjuntos.</returns>
    public CorreoSaliente Armar(MensajeCorreo mensaje)
    {
        var (plantilla, asunto, resumen, campos, adjuntos) = mensaje switch
        {
            CorreoConfirmacion m => ("confirmacion", AppResponseMessages.EmailContent.Message001, AppResponseMessages.EmailContent.Message002,
                Campos((CampoMinutos, m.MinutosVigencia.ToString(Peru)), (CampoEnlace, Enlace(opciones.RutaConfirmacion, m.Token))), []),
            CorreoRestablecimientoClave m => ("restablecimiento", AppResponseMessages.EmailContent.Message003, AppResponseMessages.EmailContent.Message004,
                Campos((CampoMinutos, m.MinutosVigencia.ToString(Peru)), (CampoEnlace, Enlace(opciones.RutaRestablecimiento, m.Token))), []),
            CorreoInvitacion m => ("invitacion", string.Format(CultureInfo.CurrentCulture, AppResponseMessages.EmailContent.Message026, m.Empresa), AppResponseMessages.EmailContent.Message027,
                Campos((CampoMinutos, m.MinutosVigencia.ToString(Peru)), (CampoEnlace, Enlace(opciones.RutaRestablecimiento, m.Token)), ("empresa", m.Empresa), ("invitador", m.Invitador)), []),
            CorreoCodigo m => ("codigo", m.Proposito == PropositoCodigoVerificacion.ConfirmacionCorreo ? AppResponseMessages.EmailContent.Message001 : AppResponseMessages.EmailContent.Message005, string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.EmailTemplates.CodeExpiration, m.MinutosVigencia),
                Campos(("codigo", m.Codigo), (CampoMinutos, m.MinutosVigencia.ToString(Peru)), ("proposito", Proposito(m.Proposito))), []),
            CorreoAvisoSeguridad m => AvisoSeguridad(m),
            CorreoComprobante m => Comprobante(m),
            CorreoAlerta m => (
                "alerta", m.Titulo, m.Titulo,
                Campos(("titulo", m.Titulo), ("mensaje", m.Mensaje)),
                (IReadOnlyList<AdjuntoCorreo>)[]),
            _ => throw new NotSupportedException(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.TechnicalTemplates.Message007, (object)(mensaje.GetType().Name)))
        };

        campos["nombre"] = mensaje.Nombre;
        campos["marca"] = opciones.NombreRemitente;
        var boton = mensaje is CorreoAlerta { Ruta: { Length: > 0 } ruta } ? opciones.UrlAplicacion + ruta : null;

        var contenidoHtml = Reemplazar(PrepararMensajes(Leer(plantilla + ".html")), campos, html: true)
            .Replace("{{boton}}", boton is null ? string.Empty : $"<p style=\"margin:0;\"><a href=\"{WebUtility.HtmlEncode(boton)}\" style=\"display:inline-block;background:#0e7490;color:#ffffff;text-decoration:none;font-weight:600;padding:12px 20px;border-radius:8px;\">{WebUtility.HtmlEncode(AppResponseMessages.EmailContent.Review)}</a></p>", StringComparison.Ordinal);
        var contenidoTexto = Reemplazar(PrepararMensajes(Leer(plantilla + ".txt")), campos, html: false)
            .Replace("{{boton}}", boton is null ? string.Empty : $"\r\n{AppResponseMessages.EmailContent.Review}: {boton}", StringComparison.Ordinal);

        var soporteHtml = string.IsNullOrWhiteSpace(opciones.CorreoSoporte)
            ? string.Empty
            : string.Format(CultureInfo.CurrentCulture, AppResponseMessages.NotificationEmail.SupportHtml, WebUtility.HtmlEncode(opciones.CorreoSoporte));
        var soporteTexto = string.IsNullOrWhiteSpace(opciones.CorreoSoporte) ? string.Empty : string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.EmailTemplates.SupportText, opciones.CorreoSoporte);
        var baseCampos = Campos(("asunto", asunto), ("resumen", resumen), ("marca", opciones.NombreRemitente), ("empresa", Empresa));
        var (firmaHtml, firmaTexto) = FirmaEmpresa();

        var html = Reemplazar(PrepararMensajes(Leer("base.html")), baseCampos, html: true)
            .Replace("{{soporte}}", soporteHtml, StringComparison.Ordinal)
            .Replace("{{firmaEmpresa}}", firmaHtml, StringComparison.Ordinal)
            .Replace("{{contenido}}", contenidoHtml, StringComparison.Ordinal);
        var texto = Reemplazar(PrepararMensajes(Leer("base.txt")), baseCampos, html: false)
            .Replace("{{soporte}}", soporteTexto, StringComparison.Ordinal)
            .Replace("{{firmaEmpresa}}", firmaTexto, StringComparison.Ordinal)
            .Replace("{{contenido}}", contenidoTexto.Trim(), StringComparison.Ordinal);

        return new CorreoSaliente(mensaje.Destinatario, asunto, html, texto.Replace("\r\n", "\n").Replace("\n", "\r\n"), adjuntos, plantilla);
    }

    private (string, string, string, Dictionary<string, string>, IReadOnlyList<AdjuntoCorreo>) AvisoSeguridad(CorreoAvisoSeguridad m)
    {
        var (titulo, descripcion) = m.Tipo switch
        {
            TipoAvisoSeguridad.VerificacionDosPasosActivada => (AppResponseMessages.EmailContent.Message006, AppResponseMessages.EmailContent.Message007),
            TipoAvisoSeguridad.VerificacionDosPasosDesactivada => (AppResponseMessages.EmailContent.Message008, AppResponseMessages.EmailContent.Message009),
            TipoAvisoSeguridad.CodigosRecuperacionNuevos => (AppResponseMessages.EmailContent.Message010, AppResponseMessages.EmailContent.Message011),
            TipoAvisoSeguridad.ClaveCambiada => (AppResponseMessages.EmailContent.Message012, AppResponseMessages.EmailContent.Message013),
            TipoAvisoSeguridad.CuentaBloqueada => (AppResponseMessages.EmailContent.Message014, AppResponseMessages.EmailContent.Message015),
            TipoAvisoSeguridad.NuevoInicioSesion => (AppResponseMessages.EmailContent.Message016, AppResponseMessages.EmailContent.Message017),
            TipoAvisoSeguridad.TelefonoVerificado => (AppResponseMessages.EmailContent.Message018, AppResponseMessages.EmailContent.Message019),
            TipoAvisoSeguridad.AccesoRestablecido => (AppResponseMessages.EmailContent.Message020, AppResponseMessages.EmailContent.Message021),
            TipoAvisoSeguridad.CorreoConfirmado => (AppResponseMessages.EmailContent.Message022, AppResponseMessages.EmailContent.Message023),
            _ => (AppResponseMessages.EmailContent.Message024, AppResponseMessages.EmailContent.Message025)
        };
        var origen = string.Join(" · ", new[] { DescribirIp(m.Ip), Navegador(m.Navegador) }.Where(x => !string.IsNullOrWhiteSpace(x)));
        var fecha = (m.FechaUtc + HoraPeru.DiferenciaUtc).ToString("dd/MM/yyyy HH:mm", Peru);

        return ("aviso-seguridad", titulo, descripcion,
            Campos(("titulo", titulo), ("descripcion", descripcion), ("fecha", fecha), ("origen", origen.Length == 0 ? AppResponseMessages.ProviderMessages.NotAvailable : origen), (CampoEnlace, opciones.UrlAplicacion + opciones.RutaSeguridad)),
            []);
    }

    private static (string, string, string, Dictionary<string, string>, IReadOnlyList<AdjuntoCorreo>) Comprobante(CorreoComprobante m)
    {
        var simbolo = m.Moneda switch { "PEN" => "S/", "USD" => "US$", "EUR" => "€", _ => m.Moneda };
        var asunto = string.Format(CultureInfo.CurrentCulture, AppResponseMessages.EmailBody.VoucherSubject, m.TipoComprobante, m.SerieNumero, m.Emisor);

        return ("comprobante", asunto, asunto,
            Campos(
                ("tipo", m.TipoComprobante), ("tipoMinuscula", m.TipoComprobante.ToLower(Peru)), ("serieNumero", m.SerieNumero),
                ("emisor", m.Emisor), ("ruc", m.RucEmisor), ("fecha", m.FechaEmision.ToString("dd/MM/yyyy", Peru)),
                ("total", $"{simbolo} {m.Total.ToString("#,##0.00", CultureInfo.InvariantCulture)}")),
            m.Adjuntos);
    }

    private string Enlace(string ruta, string token)
    {
        // El token va en el fragmento (#): el navegador no lo envía al servidor ni queda en registros de acceso.
        return $"{opciones.UrlAplicacion}{ruta}#token={Uri.EscapeDataString(token)}";
    }

    private static string Proposito(PropositoCodigoVerificacion proposito)
    {
        return proposito switch
        {
            PropositoCodigoVerificacion.RecuperacionClave => AppResponseMessages.EmailContent.RecoveryPurpose,
            PropositoCodigoVerificacion.ConfirmacionCorreo => AppResponseMessages.EmailContent.ConfirmationPurpose,
            _ => AppResponseMessages.EmailContent.OtherPurpose
        };
    }

    /// <summary>
    /// Marcas del agente de usuario y su navegador, en el orden en que se revisan.
    /// </summary>
    private static readonly (string Marca, string Nombre)[] Navegadores =
    [
        ("Edg/", "Edge"), ("OPR/", "Opera"), ("Chrome/", "Chrome"), ("Firefox/", "Firefox"), ("Safari/", "Safari")
    ];

    /// <summary>
    /// Marcas del agente de usuario y su sistema operativo, en el orden en que se revisan.
    /// </summary>
    private static readonly (string Marca, string Nombre)[] SistemasOperativos =
    [
        ("Android", "Android"), ("iPhone", "iOS"), ("iPad", "iOS"), ("Windows", "Windows"), ("Mac OS", "macOS"), ("Linux", "Linux")
    ];

    /// <summary>Resume el agente del navegador (por ejemplo, "Chrome en Windows") sin mostrarlo completo.</summary>
    /// <summary>
    /// IP legible para el aviso: una IPv4 que llega en formato IPv6 (<c>::ffff:190.12.1.8</c>) se muestra como IPv4, y
    /// la del mismo equipo (<c>::1</c> o <c>127.0.0.1</c>, en desarrollo) como "Este mismo equipo".
    /// </summary>
    /// <param name="ip">IP de la solicitud, tal como la registró la API.</param>
    /// <returns>La IP para mostrar, o <c>null</c> si no hay.</returns>
    private static string DescribirIp(string ip)
    {
        if (!IPAddress.TryParse(ip, out var direccion))
        {
            return ip;
        }

        if (direccion.IsIPv4MappedToIPv6)
        {
            direccion = direccion.MapToIPv4();
        }

        return IPAddress.IsLoopback(direccion) ? AppResponseMessages.EmailBody.LocalOrigin : direccion.ToString();
    }

    private static string Navegador(string agente)
    {
        if (string.IsNullOrWhiteSpace(agente))
        {
            return null;
        }

        // El orden importa: Edge y Opera también dicen "Chrome/", y Chrome también dice "Safari/".
        var navegador = Navegadores.FirstOrDefault(n => agente.Contains(n.Marca, StringComparison.Ordinal)).Nombre ?? AppResponseMessages.EmailBody.BrowserFallback;
        var sistema = SistemasOperativos.FirstOrDefault(s => agente.Contains(s.Marca, StringComparison.Ordinal)).Nombre;

        return sistema is null ? navegador : string.Format(CultureInfo.CurrentCulture, AppResponseMessages.EmailBody.BrowserWithSystem, navegador, sistema);
    }

    /// <summary>
    /// Firma del pie: el nombre de la empresa y, si está configurado, su sitio web enlazado
    /// (<c>ZIARON Technologies · ziaron.com</c>).
    /// </summary>
    private (string Html, string Texto) FirmaEmpresa()
    {
        var nombre = WebUtility.HtmlEncode(Empresa);
        if (!Uri.TryCreate(opciones.UrlEmpresa, UriKind.Absolute, out var web))
        {
            return (nombre, Empresa);
        }

        var sitio = WebUtility.HtmlEncode(web.Host);
        var enlace = WebUtility.HtmlEncode(web.AbsoluteUri);
        return ($"{nombre} · <a class=\"enlace\" href=\"{enlace}\" style=\"color:#0e7490;\">{sitio}</a>", $"{Empresa} · {web.AbsoluteUri}");
    }

    /// <summary>Inserta los textos comunes antes de reemplazar y escapar los datos del destinatario.</summary>
    private static string PrepararMensajes(string plantilla)
    {
        return Marcador().Replace(plantilla, marcador =>
            MensajesPlantilla.TryGetValue(marcador.Groups[1].Value, out var mensaje) ? mensaje : marcador.Value);
    }
    private static Dictionary<string, string> Campos(params (string Clave, string Valor)[] campos)
    {
        return campos.ToDictionary(c => c.Clave, c => c.Valor ?? string.Empty, StringComparer.Ordinal);
    }

    private static string Reemplazar(string plantilla, Dictionary<string, string> campos, bool html)
    {
        return Marcador().Replace(plantilla, m =>
        {
            var clave = m.Groups[1].Value;
            if (!campos.TryGetValue(clave, out var valor))
            {
                // Marcadores con HTML propio (contenido, soporte, botón): se reemplazan después.
                return m.Value;
            }

            return html ? WebUtility.HtmlEncode(valor) : valor;
        });
    }

    private static string Leer(string archivo)
    {
        return Cache.GetOrAdd(archivo, nombre =>
        {
            using var recurso = typeof(PlantillasCorreo).Assembly.GetManifestResourceStream($"Plantillas.{nombre}")
                ?? throw new InvalidOperationException(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.TechnicalTemplates.Message008, (object)(nombre)));
            using var lector = new StreamReader(recurso);
            return lector.ReadToEnd().Replace("\r\n", "\n", StringComparison.Ordinal);
        });
    }

    [GeneratedRegex(@"\{\{(\w+)\}\}")]
    private static partial Regex Marcador();
}