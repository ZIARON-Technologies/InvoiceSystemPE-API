namespace InvoiceSystemPE.Common;

public static partial class AppResponseMessages
{
    /// <summary>Mensajes de notificaciones por correo.</summary>
    public static class NotificationEmail
    {
        /// <summary>Mensaje CertificateTitle.</summary>
        public const string CertificateTitle = "Tu certificado digital está por vencer";

        /// <summary>Mensaje Day.</summary>
        public const string Day = "día";

        /// <summary>Mensaje Days.</summary>
        public const string Days = "días";

        /// <summary>Mensaje CertificateExpiresToday.</summary>
        public const string CertificateExpiresToday = "El certificado digital de {0} vence hoy. Sube el nuevo para no interrumpir la emisión de comprobantes.";

        /// <summary>Mensaje CertificateExpiresIn.</summary>
        public const string CertificateExpiresIn = "El certificado digital de {0} vence en {1} {2}. Renuévalo y súbelo para no interrumpir la emisión de comprobantes.";

        /// <summary>Mensaje SupportHtml.</summary>
        public const string SupportHtml = " ¿Necesitas ayuda? Escríbenos a <a class=\"enlace\" href=\"mailto:{0}\" style=\"color:#0e7490;\">{0}</a>.";

        /// <summary>Título del aviso de renovación.</summary>
        public const string RenewalTitle = "Tu plan está por vencer";

        /// <summary>Aviso de renovación el día del vencimiento.</summary>
        public const string RenewalExpiresToday = "Tu plan {0} vence hoy. Renuévalo desde Plan y facturación para seguir emitiendo sin interrupciones.";

        /// <summary>Aviso de renovación con días restantes.</summary>
        public const string RenewalExpiresIn = "Tu plan {0} vence en {1} {2}. Renuévalo desde Plan y facturación para seguir emitiendo sin interrupciones.";
    }
}