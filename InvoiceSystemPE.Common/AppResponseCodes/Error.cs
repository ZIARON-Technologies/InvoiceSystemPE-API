namespace InvoiceSystemPE.Common;

public static partial class AppResponseCodes
{
    public static partial class Messages
    {
        /// <summary>Códigos de la categoría Error.</summary>
        public static class Error
        {
            /// <summary>Código de ruta inexistente.</summary>
            public const string RouteNotFound = "Error.RouteNotFound";

            /// <summary>Código de método no permitido.</summary>
            public const string MethodNotAllowed = "Error.MethodNotAllowed";

            /// <summary>El valor recibido no puede convertirse o no cumple el formato esperado.</summary>
            public const string InvalidFieldValue = "Error.InvalidFieldValue";

            /// <summary>Código del mensaje ApiRequestLimit.</summary>
            public const string ApiRequestLimit = "Error.ApiRequestLimit";

            /// <summary>Código del mensaje ChangeTemporaryCredential.</summary>
            public const string ChangeTemporaryCredential = "Error.ChangeTemporaryCredential";

            /// <summary>Código del mensaje CompanyChanged.</summary>
            public const string CompanyChanged = "Error.CompanyChanged";

            /// <summary>Código del mensaje CompanyRequired.</summary>
            public const string CompanyRequired = "Error.CompanyRequired";

            /// <summary>Código del mensaje FormTooLarge.</summary>
            public const string FormTooLarge = "Error.FormTooLarge";

            /// <summary>Código del mensaje InvalidData.</summary>
            public const string InvalidData = "Error.InvalidData";

            /// <summary>Código del mensaje Operation.</summary>
            public const string Operation = "Error.Operation";

            /// <summary>Código del mensaje PlatformPermissionDenied.</summary>
            public const string PlatformPermissionDenied = "Error.PlatformPermissionDenied";

            /// <summary>Código del mensaje RequestTooLarge.</summary>
            public const string RequestTooLarge = "Error.RequestTooLarge";

            /// <summary>Código del mensaje SearchTextTooShort.</summary>
            public const string SearchTextTooShort = "Error.SearchTextTooShort";

            /// <summary>Código del mensaje TooManyAttempts.</summary>
            public const string TooManyAttempts = "Error.TooManyAttempts";

            /// <summary>Código del mensaje TransferUnavailable.</summary>
            public const string TransferUnavailable = "Error.TransferUnavailable";

            /// <summary>Código del mensaje UnexpectedError.</summary>
            public const string UnexpectedError = "Error.UnexpectedError";

            /// <summary>Código del mensaje UploadLimitUnavailable.</summary>
            public const string UploadLimitUnavailable = "Error.UploadLimitUnavailable";

            /// <summary>Código del mensaje VerificationExpired.</summary>
            public const string VerificationExpired = "Error.VerificationExpired";
        }
    }
}