namespace InvoiceSystemPE.Common;

public static partial class AppResponseMessages
{
    /// <summary>Mensajes para la configuración de webhooks.</summary>
    public static class Webhook
    {
        /// <summary>El webhook solicitado no existe o no es accesible.</summary>
        public const string NotFound = "No encontramos el webhook.";

        /// <summary>La dirección indicada no cumple los requisitos de seguridad.</summary>
        public const string InvalidUrl = "Indica una URL HTTPS pública y sin credenciales.";

        /// <summary>Los eventos indicados no corresponden al catálogo permitido.</summary>
        public const string InvalidEvents = "Elige uno o más eventos permitidos.";

        /// <summary>Descripción del evento de estado de comprobante.</summary>
        public const string DocumentStatusChanged = "Cambia el estado de un comprobante en SUNAT";

        /// <summary>Descripción del evento de estado de guía.</summary>
        public const string GuideStatusChanged = "Cambia el estado de una guía de remisión en SUNAT";
    }
}