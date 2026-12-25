namespace InvoiceSystemPE.Common;

public static partial class AppResponseMessages
{
    /// <summary>Mensajes comunes de acceso y solicitudes públicas.</summary>
    public static class PublicApi
    {
        /// <summary>El enlace compartido no está disponible.</summary>
        public const string SharedDocumentUnavailable = "El enlace del comprobante no está disponible o ha vencido.";

        /// <summary>Se necesita una credencial válida.</summary>
        public const string AuthenticationRequired = "Inicia sesión o proporciona una credencial válida.";

        /// <summary>La credencial no autoriza la operación.</summary>
        public const string PermissionDenied = "No tienes permiso para realizar esta operación.";

        /// <summary>Se necesita una clave de idempotencia para emitir un comprobante.</summary>
        public const string DocumentIdempotencyRequired = "Proporciona una clave única para identificar esta emisión y sus reintentos.";

        /// <summary>Se necesita una clave de idempotencia para emitir una guía.</summary>
        public const string GuideIdempotencyRequired = "Proporciona una clave única para identificar esta guía y sus reintentos.";

        /// <summary>Indica que el catálogo SUNAT solicitado no existe.</summary>
        public static string SunatCatalogNotFound(string number)
        {
            return $"No existe el catálogo SUNAT N.° {number}.";
        }
    }
}