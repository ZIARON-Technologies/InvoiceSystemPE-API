namespace InvoiceSystemPE.Common;

public static partial class AppResponseCodes
{
    public static partial class Messages
    {
        /// <summary>Códigos de la categoría SharedErrors.</summary>
        public static class SharedErrors
        {
            /// <summary>El código de autenticación no es válido; revisar también la hora.</summary>
            public const string AuthenticatorCodeInvalidClock = "SharedErrors.AuthenticatorCodeInvalidClock";

            /// <summary>Código del mensaje AccountNotFound.</summary>
            public const string AccountNotFound = "SharedErrors.AccountNotFound";

            /// <summary>Código del mensaje AuthenticatorCodeInvalid.</summary>
            public const string AuthenticatorCodeInvalid = "SharedErrors.AuthenticatorCodeInvalid";

            /// <summary>Código del mensaje DocumentNotFound.</summary>
            public const string DocumentNotFound = "SharedErrors.DocumentNotFound";

            /// <summary>Código del mensaje GuideNotFound.</summary>
            public const string GuideNotFound = "SharedErrors.GuideNotFound";

            /// <summary>Código del mensaje OperatorUnavailable.</summary>
            public const string OperatorUnavailable = "SharedErrors.OperatorUnavailable";

            /// <summary>Código del mensaje PaymentCardOwnerRequired.</summary>
            public const string PaymentCardOwnerRequired = "SharedErrors.PaymentCardOwnerRequired";

            /// <summary>Código del mensaje RenewalOwnerRequired.</summary>
            public const string RenewalOwnerRequired = "SharedErrors.RenewalOwnerRequired";

            /// <summary>Código del mensaje UserAdministrationDenied.</summary>
            public const string UserAdministrationDenied = "SharedErrors.UserAdministrationDenied";

            /// <summary>Código del mensaje UserNotFound.</summary>
            public const string UserNotFound = "SharedErrors.UserNotFound";

            /// <summary>Código del mensaje VerificationCodeExpired.</summary>
            public const string VerificationCodeExpired = "SharedErrors.VerificationCodeExpired";
        }
    }
}