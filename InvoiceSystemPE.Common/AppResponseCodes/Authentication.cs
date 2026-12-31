namespace InvoiceSystemPE.Common;

public static partial class AppResponseCodes
{
    public static partial class Messages
    {
        /// <summary>Códigos de la categoría Authentication.</summary>
        public static class Authentication
        {
            /// <summary>Código del bloqueo temporal de la cuenta.</summary>
            public const string AccountLocked = "Authentication.AccountLocked";

            /// <summary>Mensaje SecondFactorRequired.</summary>
            public const string SecondFactorRequired = "Authentication.SecondFactorRequired";

            /// <summary>Mensaje EmailInstructionsRequested.</summary>
            public const string EmailInstructionsRequested = "Authentication.EmailInstructionsRequested";

            /// <summary>Mensaje PhoneCodeRequested.</summary>
            public const string PhoneCodeRequested = "Authentication.PhoneCodeRequested";


            /// <summary>Código del mensaje AccountInactive.</summary>
            public const string AccountInactive = "Authentication.AccountInactive";

            /// <summary>Código del mensaje CompanyAccessDenied.</summary>
            public const string CompanyAccessDenied = "Authentication.CompanyAccessDenied";

            /// <summary>Código del mensaje EmailAlreadyRegistered.</summary>
            public const string EmailAlreadyRegistered = "Authentication.EmailAlreadyRegistered";

            /// <summary>Código del mensaje EmailUnconfirmed.</summary>
            public const string EmailUnconfirmed = "Authentication.EmailUnconfirmed";

            /// <summary>Código del mensaje InvalidCredentials.</summary>
            public const string InvalidCredentials = "Authentication.InvalidCredentials";

            /// <summary>Código del mensaje InvalidSecondFactor.</summary>
            public const string InvalidSecondFactor = "Authentication.InvalidSecondFactor";

            /// <summary>Código del mensaje PhoneBackupUnavailable.</summary>
            public const string PhoneBackupUnavailable = "Authentication.PhoneBackupUnavailable";

            /// <summary>Código del mensaje SessionExpired.</summary>
            public const string SessionExpired = "Authentication.SessionExpired";

            /// <summary>Código del mensaje SessionReplaced.</summary>
            public const string SessionReplaced = "Authentication.SessionReplaced";
        }
    }
}