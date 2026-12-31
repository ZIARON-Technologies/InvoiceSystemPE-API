namespace InvoiceSystemPE.Common;

public static partial class AppResponseMessages
{
    /// <summary>Mensajes de SecurityActivity.</summary>
    public static class SecurityActivity
    {
        /// <summary>Mensaje SignedIn.</summary>
        public const string SignedIn = "Iniciaste sesión";

        /// <summary>Mensaje NewDevice.</summary>
        public const string NewDevice = "Iniciaste sesión desde un navegador o equipo nuevo";

        /// <summary>Mensaje IncorrectCode.</summary>
        public const string IncorrectCode = "Código de verificación incorrecto al iniciar sesión";

        /// <summary>Mensaje IncorrectCredential.</summary>
        public const string IncorrectCredential = "Contraseña incorrecta al iniciar sesión";

        /// <summary>Mensaje AccountLocked.</summary>
        public const string AccountLocked = "Tu cuenta se bloqueó por intentos fallidos";

        /// <summary>Mensaje CredentialChanged.</summary>
        public const string CredentialChanged = "Cambiaste tu contraseña";

        /// <summary>Mensaje EmailConfirmed.</summary>
        public const string EmailConfirmed = "Confirmaste tu correo";

        /// <summary>Mensaje MfaEnabled.</summary>
        public const string MfaEnabled = "Activaste la verificación en dos pasos";

        /// <summary>Mensaje MfaDisabled.</summary>
        public const string MfaDisabled = "Desactivaste la verificación en dos pasos";

        /// <summary>Mensaje RecoveryCodesCreated.</summary>
        public const string RecoveryCodesCreated = "Generaste códigos de recuperación nuevos";

        /// <summary>Mensaje Reauthenticated.</summary>
        public const string Reauthenticated = "Confirmaste tu contraseña para una acción protegida";

        /// <summary>Mensaje PhoneVerified.</summary>
        public const string PhoneVerified = "Verificaste tu celular";

        /// <summary>Mensaje AccessRestored.</summary>
        public const string AccessRestored = "Se restableció el acceso a tu cuenta";

        /// <summary>Mensaje SecurityChange.</summary>
        public const string SecurityChange = "Cambio de seguridad en tu cuenta";
    }
}