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
public sealed partial class PlantillasCorreo(OpcionesEnvioCorreo opciones)
{
    private static readonly ConcurrentDictionary<string, string> Cache = new();
    private static readonly CultureInfo Peru = CultureInfo.GetCultureInfo("es-PE");

    /// <summary>Nombre de la empresa que firma el producto (el de <c>Directory.Build.props</c>).</summary>
    private static readonly string Empresa = typeof(PlantillasCorreo).Assembly.GetCustomAttribute<AssemblyCompanyAttribute>()?.Company ?? string.Empty;

    /// <summary>Arma el correo listo para enviar.</summary>
    /// <param name="mensaje">Mensaje con sus datos.</param>
    /// <returns>Asunto, HTML, texto y adjuntos.</returns>
    public CorreoSaliente Armar(MensajeCorreo mensaje)
    {
        var (plantilla, asunto, resumen, campos, adjuntos) = mensaje switch
        {
            CorreoConfirmacion m => ("confirmacion", "Confirma tu correo", "Confirma tu correo para proteger tu cuenta.",
                Campos(("minutos", m.MinutosVigencia.ToString(Peru)), ("enlace", Enlace(opciones.RutaConfirmacion, m.Token))), []),
            CorreoRestablecimientoClave m => ("restablecimiento", "Crea una contraseña nueva", "Recupera el acceso a tu cuenta.",
                Campos(("minutos", m.MinutosVigencia.ToString(Peru)), ("enlace", Enlace(opciones.RutaRestablecimiento, m.Token))), []),
            CorreoCodigo m => ("codigo", "Tu código de verificación", $"Tu código vence en {m.MinutosVigencia} minutos.",
                Campos(("codigo", m.Codigo), ("minutos", m.MinutosVigencia.ToString(Peru)), ("proposito", Proposito(m.Proposito))), []),
            CorreoAvisoSeguridad m => AvisoSeguridad(m),
            CorreoComprobante m => Comprobante(m),
            CorreoAlerta m => (
                "alerta", m.Titulo, m.Titulo,
                Campos(("titulo", m.Titulo), ("mensaje", m.Mensaje)),
                (IReadOnlyList<AdjuntoCorreo>)[]),
            _ => throw new NotSupportedException($"No hay plantilla para {mensaje.GetType().Name}.")
        };

        campos["nombre"] = mensaje.Nombre;
        campos["marca"] = opciones.NombreRemitente;
        var boton = mensaje is CorreoAlerta { Ruta: { Length: > 0 } ruta } ? opciones.UrlAplicacion + ruta : null;

        var contenidoHtml = Reemplazar(Leer(plantilla + ".html"), campos, html: true)
            .Replace("{{boton}}", boton is null ? string.Empty : $"<p style=\"margin:0;\"><a href=\"{WebUtility.HtmlEncode(boton)}\" style=\"display:inline-block;background:#0e7490;color:#ffffff;text-decoration:none;font-weight:600;padding:12px 20px;border-radius:8px;\">Revisar</a></p>", StringComparison.Ordinal);
        var contenidoTexto = Reemplazar(Leer(plantilla + ".txt"), campos, html: false)
            .Replace("{{boton}}", boton is null ? string.Empty : $"\r\nRevisar: {boton}", StringComparison.Ordinal);

        var soporteHtml = string.IsNullOrWhiteSpace(opciones.CorreoSoporte)
            ? string.Empty
            : $" ¿Necesitas ayuda? Escríbenos a <a href=\"mailto:{WebUtility.HtmlEncode(opciones.CorreoSoporte)}\" style=\"color:#0e7490;\">{WebUtility.HtmlEncode(opciones.CorreoSoporte)}</a>.";
        var soporteTexto = string.IsNullOrWhiteSpace(opciones.CorreoSoporte) ? string.Empty : $" ¿Necesitas ayuda? Escríbenos a {opciones.CorreoSoporte}.";
        var baseCampos = Campos(("asunto", asunto), ("resumen", resumen), ("marca", opciones.NombreRemitente), ("empresa", Empresa));

        var html = Reemplazar(Leer("base.html"), baseCampos, html: true)
            .Replace("{{soporte}}", soporteHtml, StringComparison.Ordinal)
            .Replace("{{contenido}}", contenidoHtml, StringComparison.Ordinal);
        var texto = Reemplazar(Leer("base.txt"), baseCampos, html: false)
            .Replace("{{soporte}}", soporteTexto, StringComparison.Ordinal)
            .Replace("{{contenido}}", contenidoTexto.Trim(), StringComparison.Ordinal);

        return new CorreoSaliente(mensaje.Destinatario, asunto, html, texto.Replace("\r\n", "\n").Replace("\n", "\r\n"), adjuntos, plantilla);
    }

    private (string, string, string, Dictionary<string, string>, IReadOnlyList<AdjuntoCorreo>) AvisoSeguridad(CorreoAvisoSeguridad m)
    {
        var (titulo, descripcion) = m.Tipo switch
        {
            TipoAvisoSeguridad.VerificacionDosPasosActivada => ("Activaste la verificación en dos pasos", "Desde ahora, al iniciar sesión te pediremos también el código de tu aplicación de autenticación."),
            TipoAvisoSeguridad.VerificacionDosPasosDesactivada => ("Desactivaste la verificación en dos pasos", "Tu cuenta quedó protegida solo con la contraseña. Te recomendamos volver a activarla."),
            TipoAvisoSeguridad.CodigosRecuperacionNuevos => ("Generaste códigos de recuperación nuevos", "Los códigos de recuperación anteriores dejaron de funcionar."),
            TipoAvisoSeguridad.ClaveCambiada => ("Tu contraseña cambió", "La contraseña de tu cuenta se cambió y se cerraron las sesiones abiertas."),
            TipoAvisoSeguridad.CuentaBloqueada => ("Bloqueamos tu cuenta por un momento", "Hubo varios intentos fallidos de iniciar sesión, así que bloqueamos tu cuenta temporalmente para protegerla."),
            TipoAvisoSeguridad.NuevoInicioSesion => ("Nuevo inicio de sesión", "Se inició sesión en tu cuenta desde un navegador o equipo que no habías usado antes."),
            TipoAvisoSeguridad.TelefonoVerificado => ("Verificaste tu celular", "Tu celular quedó verificado como respaldo de tu cuenta."),
            TipoAvisoSeguridad.AccesoRestablecido => ("Se restableció el acceso a tu cuenta", "Se generó una contraseña temporal nueva para tu cuenta y se cerraron tus sesiones. Si tenías verificación en dos pasos, quedó desactivada."),
            TipoAvisoSeguridad.CorreoConfirmado => ("Confirmaste tu correo", "Tu correo quedó confirmado: por ahí te llegarán los avisos y la ayuda para recuperar tu cuenta."),
            _ => ("Cambio de seguridad en tu cuenta", "Hubo un cambio de seguridad en tu cuenta.")
        };
        var origen = string.Join(" · ", new[] { m.Ip, Navegador(m.Navegador) }.Where(x => !string.IsNullOrWhiteSpace(x)));
        var fecha = (m.FechaUtc + HoraPeru.DiferenciaUtc).ToString("dd/MM/yyyy HH:mm", Peru);

        return ("aviso-seguridad", titulo, descripcion,
            Campos(("titulo", titulo), ("descripcion", descripcion), ("fecha", fecha), ("origen", origen.Length == 0 ? "No disponible" : origen), ("enlace", opciones.UrlAplicacion + opciones.RutaSeguridad)),
            []);
    }

    private static (string, string, string, Dictionary<string, string>, IReadOnlyList<AdjuntoCorreo>) Comprobante(CorreoComprobante m)
    {
        var simbolo = m.Moneda switch { "PEN" => "S/", "USD" => "US$", "EUR" => "€", _ => m.Moneda };
        var asunto = $"{m.TipoComprobante} {m.SerieNumero} de {m.Emisor}";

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
            PropositoCodigoVerificacion.RecuperacionClave => "crear una contraseña nueva",
            PropositoCodigoVerificacion.ConfirmacionCorreo => "confirmar tu correo",
            _ => "continuar"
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
    private static string Navegador(string agente)
    {
        if (string.IsNullOrWhiteSpace(agente))
        {
            return null;
        }

        // El orden importa: Edge y Opera también dicen "Chrome/", y Chrome también dice "Safari/".
        var navegador = Navegadores.FirstOrDefault(n => agente.Contains(n.Marca, StringComparison.Ordinal)).Nombre ?? "Navegador";
        var sistema = SistemasOperativos.FirstOrDefault(s => agente.Contains(s.Marca, StringComparison.Ordinal)).Nombre;

        return sistema is null ? navegador : $"{navegador} en {sistema}";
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
                ?? throw new InvalidOperationException($"No se encontró la plantilla de correo {nombre}.");
            using var lector = new StreamReader(recurso);
            return lector.ReadToEnd().Replace("\r\n", "\n", StringComparison.Ordinal);
        });
    }

    [GeneratedRegex(@"\{\{(\w+)\}\}")]
    private static partial Regex Marcador();
}