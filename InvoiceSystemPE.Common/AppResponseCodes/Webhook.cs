namespace InvoiceSystemPE.Common;

public static partial class AppResponseCodes
{
    public static partial class Messages
    {
        /// <summary>Códigos de la categoría Webhook.</summary>
        public static class Webhook
        {
            /// <summary>Código del mensaje InvalidEvents.</summary>
            public const string InvalidEvents = "Webhook.InvalidEvents";

            /// <summary>Código del evento de estado de comprobante.</summary>
            public const string DocumentStatusChanged = "Webhook.DocumentStatusChanged";

            /// <summary>Código del evento de estado de guía.</summary>
            public const string GuideStatusChanged = "Webhook.GuideStatusChanged";

            /// <summary>Código del mensaje InvalidUrl.</summary>
            public const string InvalidUrl = "Webhook.InvalidUrl";

            /// <summary>Código del mensaje NotFound.</summary>
            public const string NotFound = "Webhook.NotFound";
        }
    }
}