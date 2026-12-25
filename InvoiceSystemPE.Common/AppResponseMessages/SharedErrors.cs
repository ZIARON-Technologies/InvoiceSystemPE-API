namespace InvoiceSystemPE.Common;

public static partial class AppResponseMessages
{
    /// <summary>Mensajes compartidos entre operaciones de negocio.</summary>
    public static class SharedErrors
    {
        /// <summary>El código de autenticación no es válido; revisar también la hora.</summary>
        public const string AuthenticatorCodeInvalidClock = "El código no es correcto o ya se usó. Escribe el que muestra ahora tu aplicación. Revisa también que la hora de tu teléfono sea automática.";

        /// <summary>No encontramos tu usuario. Vuelve a iniciar sesión.</summary>
        public const string UserNotFound = "No encontramos tu usuario. Vuelve a iniciar sesión.";

        /// <summary>No encontramos la guía de remisión.</summary>
        public const string GuideNotFound = "No encontramos la guía de remisión.";

        /// <summary>No encontramos el comprobante.</summary>
        public const string DocumentNotFound = "No encontramos el comprobante.";

        /// <summary>El operador no está disponible.</summary>
        public const string OperatorUnavailable = "El operador no está disponible.";

        /// <summary>No encontramos la cuenta de la empresa activa.</summary>
        public const string AccountNotFound = "No encontramos la cuenta de la empresa activa.";

        /// <summary>Solo el propietario puede administrar la renovación.</summary>
        public const string RenewalOwnerRequired = "Solo el propietario puede administrar la renovación.";

        /// <summary>Solo el propietario puede administrar las tarjetas de la cuenta.</summary>
        public const string PaymentCardOwnerRequired = "Solo el propietario puede administrar las tarjetas de la cuenta.";

        /// <summary>Tu acceso ya no permite administrar usuarios de esta empresa.</summary>
        public const string UserAdministrationDenied = "Tu acceso ya no permite administrar usuarios de esta empresa.";

        /// <summary>El código no es correcto o ya venció. Pide uno nuevo si lo necesitas.</summary>
        public const string VerificationCodeExpired = "El código no es correcto o ya venció. Pide uno nuevo si lo necesitas.";

        /// <summary>El código no es correcto o ya se usó. Escribe el que muestra ahora tu aplicación.</summary>
        public const string AuthenticatorCodeInvalid = "El código no es correcto o ya se usó. Escribe el que muestra ahora tu aplicación.";
    }
}