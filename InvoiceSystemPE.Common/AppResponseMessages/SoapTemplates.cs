namespace InvoiceSystemPE.Common;

public static partial class AppResponseMessages
{
    /// <summary>Plantillas de SoapTemplates.</summary>
    public static class SoapTemplates
    {
        /// <summary>Plantilla InvalidXml.</summary>
        public const string InvalidXml = "SUNAT respondió algo que no es XML: {0}";

        /// <summary>Plantilla MissingResponse.</summary>
        public const string MissingResponse = "La respuesta de SUNAT no trae {0}Response.";

        /// <summary>Plantilla HttpError.</summary>
        public const string HttpError = "SUNAT respondió HTTP {0}: {1}";

        /// <summary>Plantilla Timeout.</summary>
        public const string Timeout = "SUNAT no respondió en {0} segundos.";

        /// <summary>Plantilla ConnectionFailed.</summary>
        public const string ConnectionFailed = "No se pudo conectar con SUNAT: {0}";
    }
}