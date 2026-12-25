namespace InvoiceSystemPE.Common;

public static partial class AppResponseCodes
{
    public static partial class Messages
    {
        /// <summary>Plantillas de SoapTemplates.</summary>
        public static class SoapTemplates
        {
            /// <summary>Plantilla InvalidXml.</summary>
            public const string InvalidXml = "SoapTemplates.InvalidXml";

            /// <summary>Plantilla MissingResponse.</summary>
            public const string MissingResponse = "SoapTemplates.MissingResponse";

            /// <summary>Plantilla HttpError.</summary>
            public const string HttpError = "SoapTemplates.HttpError";

            /// <summary>Plantilla Timeout.</summary>
            public const string Timeout = "SoapTemplates.Timeout";

            /// <summary>Plantilla ConnectionFailed.</summary>
            public const string ConnectionFailed = "SoapTemplates.ConnectionFailed";
        }
    }
}