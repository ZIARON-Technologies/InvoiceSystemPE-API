namespace InvoiceSystemPE.Common;

public static partial class AppResponseMessages
{
    /// <summary>Textos informativos de la documentación de la API.</summary>
    public static class ApiDocumentation
    {
        /// <summary>Nombre de la API interna en Swagger.</summary>
        public const string InternalMenu = "API interna";

        /// <summary>Nombre de la API pública en Swagger.</summary>
        public const string PublicMenu = "API pública v1";

        /// <summary>Texto InternalTitle de la documentación.</summary>
        public const string InternalTitle = "InvoiceSystemPE API";

        /// <summary>Texto InternalDescription de la documentación.</summary>
        public const string InternalDescription = "API de facturación electrónica SUNAT (Perú): facturas, boletas, notas de crédito y débito.";

        /// <summary>Texto PublicTitle de la documentación.</summary>
        public const string PublicTitle = "InvoiceSystemPE API pública";

        /// <summary>Texto PublicDescription de la documentación.</summary>
        public const string PublicDescription = "API versionada para integradores. Usa la cabecera X-Api-Key; sus contratos se mantienen compatibles dentro de v1.";

        /// <summary>Texto BearerDescription de la documentación.</summary>
        public const string BearerDescription = "Token de acceso (accessToken) que devuelve POST /api/auth/iniciar-sesion.";

        /// <summary>Texto ApiKeyDescription de la documentación.</summary>
        public const string ApiKeyDescription = "API key de sandbox o producción. Nunca la envíes desde código JavaScript público.";
    }
}