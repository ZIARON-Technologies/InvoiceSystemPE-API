namespace InvoiceSystemPE.Common;

public static partial class AppResponseMessages
{
    /// <summary>Textos compartidos de las plantillas de correo.</summary>
    public static class EmailBody
    {
        /// <summary>Texto VoucherSubject del correo.</summary>
        public const string VoucherSubject = "{0} {1} de {2}";

        /// <summary>Origen cuando la solicitud llega desde el mismo equipo del servidor (desarrollo local).</summary>
        public const string LocalOrigin = "Este mismo equipo (localhost)";

        /// <summary>Texto BrowserFallback del correo.</summary>
        public const string BrowserFallback = "Navegador";

        /// <summary>Texto BrowserWithSystem del correo.</summary>
        public const string BrowserWithSystem = "{0} en {1}";

        /// <summary>Texto AlertGreeting del correo.</summary>
        public const string AlertGreeting = "Hola, {{nombre}}. {{mensaje}}";

        /// <summary>Texto SecurityGreeting del correo.</summary>
        public const string SecurityGreeting = "Hola, {{nombre}}. {{descripcion}}";

        /// <summary>Texto IssueDateLabel del correo.</summary>
        public const string IssueDateLabel = "Fecha de emisión";

        /// <summary>Texto DateLabel del correo.</summary>
        public const string DateLabel = "Fecha";

        /// <summary>Texto OriginLabel del correo.</summary>
        public const string OriginLabel = "Desde";

        /// <summary>Texto PeruTime del correo.</summary>
        public const string PeruTime = "hora de Perú";

        /// <summary>Texto IssuerLabel del correo.</summary>
        public const string IssuerLabel = "Emisor";

        /// <summary>Texto VoucherLabel del correo.</summary>
        public const string VoucherLabel = "Comprobante";

        /// <summary>Texto TotalLabel del correo.</summary>
        public const string TotalLabel = "Total";

        /// <summary>Texto SecurityAdviceHtml del correo.</summary>
        public const string SecurityAdviceHtml = "Si fuiste tú, no tienes que hacer nada. Si no reconoces este cambio, cambia tu contraseña y revisa la seguridad de tu cuenta cuanto antes.";

        /// <summary>Texto SecurityAdviceText del correo.</summary>
        public const string SecurityAdviceText = "Si fuiste tú, no tienes que hacer nada. Si no reconoces este cambio, cambia tu contraseña y revisa la seguridad de tu cuenta cuanto antes:";

        /// <summary>Texto SecurityButton del correo.</summary>
        public const string SecurityButton = "Revisar mi seguridad";

        /// <summary>Texto VoucherIntro del correo.</summary>
        public const string VoucherIntro = "Hola, {{nombre}}. {{emisor}} te envía su {{tipoMinuscula}}. Adjuntamos el PDF (representación impresa) y el XML (el comprobante electrónico con validez legal).";

        /// <summary>Texto VoucherAdvice del correo.</summary>
        public const string VoucherAdvice = "Puedes verificar el comprobante en la consulta de comprobantes electrónicos de SUNAT. Si tienes dudas sobre la compra, comunícate con {{emisor}}.";

        /// <summary>Texto AutomatedNotice del correo.</summary>
        public const string AutomatedNotice = "Mensaje automático de {{marca}}; no lo respondas.";

        /// <summary>Texto ProductNotice del correo.</summary>
        public const string ProductNotice = "{{marca}} es un producto de {{firmaEmpresa}}.";

        /// <summary>Texto BrandTagline del correo.</summary>
        public const string BrandTagline = "Facturación electrónica";

        /// <summary>Texto ConfirmationIntro del correo.</summary>
        public const string ConfirmationIntro = "Hola, {{nombre}}. Confirma que este correo es tuyo: así podrás recuperar tu cuenta si olvidas tu contraseña y recibirás los avisos de seguridad.";

        /// <summary>Texto ConfirmationButton del correo.</summary>
        public const string ConfirmationButton = "Confirmar mi correo";

        /// <summary>Texto LinkExpiryHtml del correo.</summary>
        public const string LinkExpiryHtml = "El enlace vence en {{minutos}} minutos y sirve una sola vez. Si el botón no abre, copia esta dirección en tu navegador:";

        /// <summary>Texto ConfirmationLinkText del correo.</summary>
        public const string ConfirmationLinkText = "Abre este enlace para confirmarlo (vence en {{minutos}} minutos y sirve una sola vez):";

        /// <summary>Texto ConfirmationSafety del correo.</summary>
        public const string ConfirmationSafety = "Si no creaste una cuenta en {{marca}}, ignora este correo.";

        /// <summary>Texto RecoveryIntroHtml del correo.</summary>
        public const string RecoveryIntroHtml = "Hola, {{nombre}}. Recibimos un pedido para recuperar el acceso a tu cuenta. Pulsa el botón para crear una contraseña nueva.";

        /// <summary>Texto RecoveryIntroText del correo.</summary>
        public const string RecoveryIntroText = "Hola, {{nombre}}. Recibimos un pedido para recuperar el acceso a tu cuenta.";

        /// <summary>Texto RecoveryButton del correo.</summary>
        public const string RecoveryButton = "Crear contraseña nueva";

        /// <summary>Texto RecoveryLinkText del correo.</summary>
        public const string RecoveryLinkText = "Abre este enlace para crear una contraseña nueva (vence en {{minutos}} minutos y sirve una sola vez):";

        /// <summary>Texto RecoverySafety del correo.</summary>
        public const string RecoverySafety = "Si no lo pediste, ignora este correo: tu contraseña no cambia.";

        /// <summary>Texto InvitationTitle del correo.</summary>
        public const string InvitationTitle = "Te invitaron a {{empresa}}";

        /// <summary>Texto InvitationIntro del correo.</summary>
        public const string InvitationIntro = "Hola, {{nombre}}. {{invitador}} te dio acceso a la empresa {{empresa}} en {{marca}}. Crea tu contraseña para entrar.";

        /// <summary>Texto InvitationButton del correo.</summary>
        public const string InvitationButton = "Crear mi contraseña";

        /// <summary>Texto InvitationLinkText del correo.</summary>
        public const string InvitationLinkText = "Abre este enlace para crear tu contraseña (vence en {{minutos}} minutos y sirve una sola vez):";

        /// <summary>Texto InvitationSafety del correo.</summary>
        public const string InvitationSafety = "Si el enlace venció, entra a {{marca}} y usa «¿Olvidaste tu contraseña?» con este correo. Si no esperabas esta invitación, ignora este correo.";

        /// <summary>Texto VerificationIntro del correo.</summary>
        public const string VerificationIntro = "Hola, {{nombre}}. Copia este código y pégalo en {{marca}} para {{proposito}}:";

        /// <summary>Texto VerificationExpiry del correo.</summary>
        public const string VerificationExpiry = "Vence en {{minutos}} minutos y admite pocos intentos. Si pides otro, este deja de servir.";

        /// <summary>Texto VerificationSafety del correo.</summary>
        public const string VerificationSafety = "No lo compartas: nadie de {{marca}} te lo pedirá. Si no lo pediste, ignora este correo.";
    }
}