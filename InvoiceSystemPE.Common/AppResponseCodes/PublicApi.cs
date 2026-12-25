namespace InvoiceSystemPE.Common;

public static partial class AppResponseCodes
{
    public static partial class Messages
    {
        /// <summary>Códigos de la categoría PublicApi.</summary>
        public static class PublicApi
        {
            /// <summary>Código para un catálogo SUNAT inexistente.</summary>
            public const string SunatCatalogNotFound = "PublicApi.SunatCatalogNotFound";

            /// <summary>El enlace compartido no está disponible.</summary>
            public const string SharedDocumentUnavailable = "PublicApi.SharedDocumentUnavailable";

            /// <summary>Código del mensaje AuthenticationRequired.</summary>
            public const string AuthenticationRequired = "PublicApi.AuthenticationRequired";

            /// <summary>Código del mensaje DocumentIdempotencyRequired.</summary>
            public const string DocumentIdempotencyRequired = "PublicApi.DocumentIdempotencyRequired";

            /// <summary>Código del mensaje GuideIdempotencyRequired.</summary>
            public const string GuideIdempotencyRequired = "PublicApi.GuideIdempotencyRequired";

            /// <summary>Código del mensaje PermissionDenied.</summary>
            public const string PermissionDenied = "PublicApi.PermissionDenied";
        }
    }
}