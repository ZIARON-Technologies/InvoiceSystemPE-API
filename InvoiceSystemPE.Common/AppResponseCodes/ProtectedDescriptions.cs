namespace InvoiceSystemPE.Common;

public static partial class AppResponseCodes
{
    public static partial class Messages
    {
        /// <summary>Descripciones técnicas sin datos sensibles.</summary>
        public static class ProtectedDescriptions
        {
            /// <summary>Descripción ThreeDsData.</summary>
            public const string ThreeDsData = "ProtectedDescriptions.ThreeDsData";

            /// <summary>Descripción TokenizedRequest.</summary>
            public const string TokenizedRequest = "ProtectedDescriptions.TokenizedRequest";

            /// <summary>Descripción AuthenticationRequest.</summary>
            public const string AuthenticationRequest = "ProtectedDescriptions.AuthenticationRequest";

            /// <summary>Descripción PaymentRequest.</summary>
            public const string PaymentRequest = "ProtectedDescriptions.PaymentRequest";
        }
    }
}