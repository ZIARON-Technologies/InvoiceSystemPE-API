namespace InvoiceSystemPE.Common;

public static partial class AppResponseCodes
{
    public static partial class Messages
    {
        /// <summary>Códigos de mensajes de validación con valores variables.</summary>
        public static class ValidationDetails
        {
            /// <summary>Código de un error de cálculo del comprobante.</summary>
            public const string CalculationFailure = "ValidationDetails.CalculationFailure";

            /// <summary>Código de ChooseOrigin.</summary>
            public const string ChooseOrigin = "ValidationDetails.ChooseOrigin";

            /// <summary>Código de ChooseType.</summary>
            public const string ChooseType = "ValidationDetails.ChooseType";

            /// <summary>Código de ChooseResult.</summary>
            public const string ChooseResult = "ValidationDetails.ChooseResult";

            /// <summary>Código de EmissionDateLimit.</summary>
            public const string EmissionDateLimit = "ValidationDetails.EmissionDateLimit";

            /// <summary>Código de GuideSeriesPrefix.</summary>
            public const string GuideSeriesPrefix = "ValidationDetails.GuideSeriesPrefix";

            /// <summary>Código de SupportTicket.</summary>
            public const string SupportTicket = "ValidationDetails.SupportTicket";
        }
    }
}