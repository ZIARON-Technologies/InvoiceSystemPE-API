using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Email;
using InvoiceSystemPE.Domain.Sunat;
using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Reflection;
using System.Text.RegularExpressions;

namespace InvoiceSystemPE.Infrastructure.Email;

/// <summary>
/// Arma cada correo con su plantilla (carpeta <c>Correo/Plantillas</c>, incrustada en el ensamblado): un archivo
/// <c>.html</c> y uno <c>.txt</c> por operación, dentro del diseño común <c>base</c>. Los marcadores <c>{{field}}</c>
/// se reemplazan escapando el HTML; nunca se inserta texto del usuario sin escapar.
/// </summary>
public sealed partial class EmailTemplateRenderer(EmailSubmissionOptions options) : IEmailTemplateRenderer
{
    private static readonly ConcurrentDictionary<string, string> Cache = new();
    private static readonly CultureInfo Peru = CultureInfo.GetCultureInfo("es-PE");

    /// <summary>Campo de las plantillas con los minutos de vigencia del enlace o código.</summary>
    private const string FieldMinutes = "minutes";

    /// <summary>Campo de las plantillas con el enlace de la acción.</summary>
    private const string LinkField = "link";

    /// <summary>Mensajes del catálogo utilizados en las plantillas de correo.</summary>
    private static readonly Dictionary<string, string> TemplateMessages = new(StringComparer.Ordinal)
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
    private static readonly string Company = typeof(EmailTemplateRenderer).Assembly.GetCustomAttribute<AssemblyCompanyAttribute>()?.Company ?? string.Empty;

    /// <summary>Arma el correo listo para enviar.</summary>
    /// <param name="message">Mensaje con sus datos.</param>
    /// <param name="texts">Textos del área de correos en el idioma del destinatario; si es null, en español.</param>
    /// <returns>Asunto, HTML, texto y adjuntos.</returns>
    public OutgoingEmail Build(EmailMessage message, IReadOnlyDictionary<string, string> texts = null)
    {
        var t = new Localizer(texts);
        var (template, subject, summary, fields, attachments) = message switch
        {
            ConfirmationEmail m => ("confirmation", t.T(AppResponseMessages.EmailContent.Message001), t.T(AppResponseMessages.EmailContent.Message002),
                Fields((FieldMinutes, m.ValidityMinutes.ToString(Peru)), (LinkField, Link(options.ConfirmationPath, m.Token))), []),
            PasswordResetEmail m => ("reset", t.T(AppResponseMessages.EmailContent.Message003), t.T(AppResponseMessages.EmailContent.Message004),
                Fields((FieldMinutes, m.ValidityMinutes.ToString(Peru)), (LinkField, Link(options.ResetPath, m.Token))), []),
            InvitationEmail m => ("invitation", string.Format(CultureInfo.CurrentCulture, t.T(AppResponseMessages.EmailContent.Message026), m.Company), t.T(AppResponseMessages.EmailContent.Message027),
                Fields((FieldMinutes, m.ValidityMinutes.ToString(Peru)), (LinkField, Link(options.ResetPath, m.Token)), ("company", m.Company), ("inviter", m.Inviter)), []),
            CodeEmail m => ("code", m.Purpose == VerificationCodePurpose.EmailConfirmation ? t.T(AppResponseMessages.EmailContent.Message001) : t.T(AppResponseMessages.EmailContent.Message005), string.Format(System.Globalization.CultureInfo.CurrentCulture, t.T(AppResponseMessages.EmailTemplates.CodeExpiration), m.ValidityMinutes),
                Fields(("code", m.Code), (FieldMinutes, m.ValidityMinutes.ToString(Peru)), ("purpose", Purpose(m.Purpose, t))), []),
            SecurityNoticeEmail m => SecurityNotice(m, t),
            DocumentEmail m => Document(m, t),
            AlertEmail m => (
                "alert", m.Title, m.Title,
                Fields(("title", m.Title), ("message", m.Message)),
                (IReadOnlyList<EmailAttachment>)[]),
            _ => throw new NotSupportedException(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.TechnicalTemplates.Message007, (object)(message.GetType().Name)))
        };

        fields["name"] = message.Name;
        fields["brand"] = options.SenderName;
        var button = message is AlertEmail { Path: { Length: > 0 } path } ? options.ApplicationUrl + path : null;

        var htmlContent = Replace(PrepareMessages(t, Read(template + ".html")), fields, html: true)
            .Replace("{{button}}", button is null ? string.Empty : $"<p style=\"margin:0;\"><a href=\"{WebUtility.HtmlEncode(button)}\" style=\"display:inline-block;background:#0e7490;color:#ffffff;text-decoration:none;font-weight:600;padding:12px 20px;border-radius:8px;\">{WebUtility.HtmlEncode(t.T(AppResponseMessages.EmailContent.Review))}</a></p>", StringComparison.Ordinal);
        var textContent = Replace(PrepareMessages(t, Read(template + ".txt")), fields, html: false)
            .Replace("{{button}}", button is null ? string.Empty : $"\r\n{t.T(AppResponseMessages.EmailContent.Review)}: {button}", StringComparison.Ordinal);

        var htmlSupport = string.IsNullOrWhiteSpace(options.SupportEmail)
            ? string.Empty
            : string.Format(CultureInfo.CurrentCulture, t.T(AppResponseMessages.NotificationEmail.SupportHtml), WebUtility.HtmlEncode(options.SupportEmail));
        var textSupport = string.IsNullOrWhiteSpace(options.SupportEmail) ? string.Empty : string.Format(System.Globalization.CultureInfo.CurrentCulture, t.T(AppResponseMessages.EmailTemplates.SupportText), options.SupportEmail);
        var fieldsBase = Fields(("subject", subject), ("summary", summary), ("brand", options.SenderName), ("company", Company));
        var (htmlSignature, textSignature) = CompanySignature();

        var html = Replace(PrepareMessages(t, Read("base.html")), fieldsBase, html: true)
            .Replace("{{support}}", htmlSupport, StringComparison.Ordinal)
            .Replace("{{companySignature}}", htmlSignature, StringComparison.Ordinal)
            .Replace("{{content}}", htmlContent, StringComparison.Ordinal);
        var text = Replace(PrepareMessages(t, Read("base.txt")), fieldsBase, html: false)
            .Replace("{{support}}", textSupport, StringComparison.Ordinal)
            .Replace("{{companySignature}}", textSignature, StringComparison.Ordinal)
            .Replace("{{content}}", textContent.Trim(), StringComparison.Ordinal);

        return new OutgoingEmail(message.Recipient, subject, html, text.Replace("\r\n", "\n").Replace("\n", "\r\n"), attachments, template);
    }

    private (string, string, string, Dictionary<string, string>, IReadOnlyList<EmailAttachment>) SecurityNotice(SecurityNoticeEmail m, Localizer t)
    {
        var (title, description) = m.Type switch
        {
            SecurityNoticeType.ActivatedStepTwoVerification => (t.T(AppResponseMessages.EmailContent.Message006), t.T(AppResponseMessages.EmailContent.Message007)),
            SecurityNoticeType.DeactivatedStepTwoVerification => (t.T(AppResponseMessages.EmailContent.Message008), t.T(AppResponseMessages.EmailContent.Message009)),
            SecurityNoticeType.NewRecoveryCodes => (t.T(AppResponseMessages.EmailContent.Message010), t.T(AppResponseMessages.EmailContent.Message011)),
            SecurityNoticeType.CredentialChanged => (t.T(AppResponseMessages.EmailContent.Message012), t.T(AppResponseMessages.EmailContent.Message013)),
            SecurityNoticeType.BlockedAccount => (t.T(AppResponseMessages.EmailContent.Message014), t.T(AppResponseMessages.EmailContent.Message015)),
            SecurityNoticeType.SessionNewStart => (t.T(AppResponseMessages.EmailContent.Message016), t.T(AppResponseMessages.EmailContent.Message017)),
            SecurityNoticeType.PhoneVerified => (t.T(AppResponseMessages.EmailContent.Message018), t.T(AppResponseMessages.EmailContent.Message019)),
            SecurityNoticeType.ResetAccess => (t.T(AppResponseMessages.EmailContent.Message020), t.T(AppResponseMessages.EmailContent.Message021)),
            SecurityNoticeType.EmailConfirmed => (t.T(AppResponseMessages.EmailContent.Message022), t.T(AppResponseMessages.EmailContent.Message023)),
            _ => (t.T(AppResponseMessages.EmailContent.Message024), t.T(AppResponseMessages.EmailContent.Message025))
        };
        var source = string.Join(" · ", new[] { DescribeIp(m.Ip, t), Browser(m.Browser, t) }.Where(x => !string.IsNullOrWhiteSpace(x)));
        var date = (m.DateUtc + PeruTime.DifferenceUtc).ToString("dd/MM/yyyy HH:mm", Peru);

        return ("security-notice", title, description,
            Fields(("title", title), ("description", description), ("date", date), ("source", source.Length == 0 ? t.T(AppResponseMessages.ProviderMessages.NotAvailable) : source), (LinkField, options.ApplicationUrl + options.SecurityPath)),
            []);
    }

    private static (string, string, string, Dictionary<string, string>, IReadOnlyList<EmailAttachment>) Document(DocumentEmail m, Localizer t)
    {
        var symbol = m.Currency switch { "PEN" => "S/", "USD" => "US$", "EUR" => "€", _ => m.Currency };
        var subject = string.Format(CultureInfo.CurrentCulture, t.T(AppResponseMessages.EmailBody.VoucherSubject), m.DocumentType, m.SeriesNumber, m.Issuer);

        return ("document", subject, subject,
            Fields(
                ("type", m.DocumentType), ("lowercaseType", m.DocumentType.ToLower(Peru)), ("seriesNumber", m.SeriesNumber),
                ("issuer", m.Issuer), ("ruc", m.IssuerRuc), ("date", m.IssueDate.ToString("dd/MM/yyyy", Peru)),
                ("total", $"{symbol} {m.Total.ToString("#,##0.00", CultureInfo.InvariantCulture)}")),
            m.Attachments);
    }

    private string Link(string path, string token)
    {
        // El token va en el fragmento (#): el navegador no lo envía al servidor ni queda en registros de acceso.
        return $"{options.ApplicationUrl}{path}#token={Uri.EscapeDataString(token)}";
    }

    private static string Purpose(VerificationCodePurpose purpose, Localizer t)
    {
        return purpose switch
        {
            VerificationCodePurpose.PasswordRecovery => t.T(AppResponseMessages.EmailContent.RecoveryPurpose),
            VerificationCodePurpose.EmailConfirmation => t.T(AppResponseMessages.EmailContent.ConfirmationPurpose),
            _ => t.T(AppResponseMessages.EmailContent.OtherPurpose)
        };
    }

    /// <summary>
    /// Marcas del agente de usuario y su navegador, en el orden en que se revisan.
    /// </summary>
    private static readonly (string Brand, string Name)[] Browsers =
    [
        ("Edg/", "Edge"), ("OPR/", "Opera"), ("Chrome/", "Chrome"), ("Firefox/", "Firefox"), ("Safari/", "Safari")
    ];

    /// <summary>
    /// Marcas del agente de usuario y su sistema operativo, en el orden en que se revisan.
    /// </summary>
    private static readonly (string Brand, string Name)[] OperationalSystems =
    [
        ("Android", "Android"), ("iPhone", "iOS"), ("iPad", "iOS"), ("Windows", "Windows"), ("Mac OS", "macOS"), ("Linux", "Linux")
    ];

    /// <summary>
    /// IP legible para el aviso: una IPv4 que llega en formato IPv6 (<c>::ffff:190.12.1.8</c>) se muestra como IPv4, y
    /// la del mismo equipo (<c>::1</c> o <c>127.0.0.1</c>, en desarrollo) como "Este mismo equipo".
    /// </summary>
    /// <param name="ip">IP de la solicitud, tal como la registró la API.</param>
    /// <param name="t">Textos en el idioma del destinatario.</param>
    /// <returns>La IP para mostrar, o <c>null</c> si no hay.</returns>
    private static string DescribeIp(string ip, Localizer t)
    {
        if (!IPAddress.TryParse(ip, out var address))
        {
            return ip;
        }

        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        return IPAddress.IsLoopback(address) ? t.T(AppResponseMessages.EmailBody.LocalOrigin) : address.ToString();
    }

    private static string Browser(string agent, Localizer t)
    {
        if (string.IsNullOrWhiteSpace(agent))
        {
            return null;
        }

        // El orden importa: Edge y Opera también dicen "Chrome/", y Chrome también dice "Safari/".
        var browser = Browsers.FirstOrDefault(n => agent.Contains(n.Brand, StringComparison.Ordinal)).Name ?? t.T(AppResponseMessages.EmailBody.BrowserFallback);
        var system = OperationalSystems.FirstOrDefault(s => agent.Contains(s.Brand, StringComparison.Ordinal)).Name;

        return system is null ? browser : string.Format(CultureInfo.CurrentCulture, t.T(AppResponseMessages.EmailBody.BrowserWithSystem), browser, system);
    }

    /// <summary>
    /// Firma del pie: el nombre de la empresa y, si está configurado, su sitio web enlazado
    /// (<c>ZIARON Technologies · ziaron.com</c>).
    /// </summary>
    private (string Html, string Text) CompanySignature()
    {
        var name = WebUtility.HtmlEncode(Company);
        if (!Uri.TryCreate(options.CompanyUrl, UriKind.Absolute, out var web))
        {
            return (name, Company);
        }

        var site = WebUtility.HtmlEncode(web.Host);
        var link = WebUtility.HtmlEncode(web.AbsoluteUri);
        return ($"{name} · <a class=\"enlace\" href=\"{link}\" style=\"color:#0e7490;\">{site}</a>", $"{Company} · {web.AbsoluteUri}");
    }

    /// <summary>Inserta los textos comunes antes de reemplazar y escapar los datos del destinatario.</summary>
    private static string PrepareMessages(Localizer t, string template)
    {
        return Marker().Replace(template, marker =>
            TemplateMessages.TryGetValue(marker.Groups[1].Value, out var message) ? t.T(message) : marker.Value);
    }
    private static Dictionary<string, string> Fields(params (string Key, string Value)[] fields)
    {
        return fields.ToDictionary(c => c.Key, c => c.Value ?? string.Empty, StringComparer.Ordinal);
    }

    private static string Replace(string template, Dictionary<string, string> fields, bool html)
    {
        return Marker().Replace(template, m =>
        {
            var key = m.Groups[1].Value;
            if (!fields.TryGetValue(key, out var value))
            {
                // Marcadores con HTML propio (contenido, soporte, botón): se reemplazan después.
                return m.Value;
            }

            return html ? WebUtility.HtmlEncode(value) : value;
        });
    }

    private static string Read(string file)
    {
        return Cache.GetOrAdd(file, name =>
        {
            using var resource = typeof(EmailTemplateRenderer).Assembly.GetManifestResourceStream($"Templates.{name}")
                ?? throw new InvalidOperationException(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.TechnicalTemplates.Message008, (object)(name)));
            using var reader = new StreamReader(resource);
            return reader.ReadToEnd().Replace("\r\n", "\n", StringComparison.Ordinal);
        });
    }

    [GeneratedRegex(@"\{\{(\w+)\}\}")]
    private static partial Regex Marker();

    /// <summary>
    /// Textos del correo en el idioma del destinatario: busca cada mensaje por su código estable y, si no hay
    /// traducción, deja el texto en español.
    /// </summary>
    /// <param name="texts">Textos del área de correos en el idioma del destinatario (puede ser null).</param>
    private sealed class Localizer(IReadOnlyDictionary<string, string> texts)
    {
        /// <summary>
        /// Traduce un mensaje de <see cref="AppResponseMessages"/>.
        /// </summary>
        /// <param name="message">Mensaje en español.</param>
        /// <returns>El mensaje traducido, o el original.</returns>
        public string T(string message)
        {
            if (texts is null || string.IsNullOrEmpty(message))
            {
                return message;
            }

            var code = AppResponseCodes.FindMessageCode(message);

            return code is not null && texts.TryGetValue(code, out var translated) ? translated : message;
        }
    }
}