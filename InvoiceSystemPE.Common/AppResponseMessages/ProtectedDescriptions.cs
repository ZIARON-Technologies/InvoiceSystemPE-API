namespace InvoiceSystemPE.Common;

public static partial class AppResponseMessages
{
    /// <summary>Descripciones técnicas sin datos sensibles.</summary>
    public static class ProtectedDescriptions
    {
        /// <summary>Descripción ThreeDsData.</summary>
        public const string ThreeDsData = "Autenticación 3DS [protegida]";

        /// <summary>Descripción TokenizedRequest.</summary>
        public const string TokenizedRequest = "Solicitud de cargo tokenizado [protegida]";

        /// <summary>Descripción AuthenticationRequest.</summary>
        public const string AuthenticationRequest = "Solicitud de autenticación de cargo [protegida]";

        /// <summary>Descripción PaymentRequest.</summary>
        public const string PaymentRequest = "Orden={0}, Importe={1}, Token=[protegido]";
    }
}