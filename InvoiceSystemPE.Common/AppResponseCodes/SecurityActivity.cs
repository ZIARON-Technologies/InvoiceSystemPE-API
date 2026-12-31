namespace InvoiceSystemPE.Common;

public static partial class AppResponseCodes
{
    public static partial class Messages
    {
        /// <summary>Códigos de SecurityActivity.</summary>
        public static class SecurityActivity
        {
            /// <summary>Código SignedIn.</summary>
            public const string SignedIn = "SecurityActivity.SignedIn";

            /// <summary>Código NewDevice.</summary>
            public const string NewDevice = "SecurityActivity.NewDevice";

            /// <summary>Código IncorrectCode.</summary>
            public const string IncorrectCode = "SecurityActivity.IncorrectCode";

            /// <summary>Código IncorrectCredential.</summary>
            public const string IncorrectCredential = "SecurityActivity.IncorrectCredential";

            /// <summary>Código AccountLocked.</summary>
            public const string AccountLocked = "SecurityActivity.AccountLocked";

            /// <summary>Código CredentialChanged.</summary>
            public const string CredentialChanged = "SecurityActivity.CredentialChanged";

            /// <summary>Código EmailConfirmed.</summary>
            public const string EmailConfirmed = "SecurityActivity.EmailConfirmed";

            /// <summary>Código MfaEnabled.</summary>
            public const string MfaEnabled = "SecurityActivity.MfaEnabled";

            /// <summary>Código MfaDisabled.</summary>
            public const string MfaDisabled = "SecurityActivity.MfaDisabled";

            /// <summary>Código RecoveryCodesCreated.</summary>
            public const string RecoveryCodesCreated = "SecurityActivity.RecoveryCodesCreated";

            /// <summary>Código Reauthenticated.</summary>
            public const string Reauthenticated = "SecurityActivity.Reauthenticated";

            /// <summary>Código PhoneVerified.</summary>
            public const string PhoneVerified = "SecurityActivity.PhoneVerified";

            /// <summary>Código AccessRestored.</summary>
            public const string AccessRestored = "SecurityActivity.AccessRestored";

            /// <summary>Código SecurityChange.</summary>
            public const string SecurityChange = "SecurityActivity.SecurityChange";
        }
    }
}