namespace InvoiceSystemPE.Common;

public static partial class AppResponseMessages
{
    /// <summary>Mensajes de autenticación y sesión.</summary>
    public static class Authentication
    {
        /// <summary>Mensaje SecondFactorRequired.</summary>
        public const string SecondFactorRequired = "Continúa con la verificación en dos pasos para iniciar sesión.";

        /// <summary>Mensaje EmailInstructionsRequested.</summary>
        public const string EmailInstructionsRequested = "Si corresponde, recibirás instrucciones en el correo indicado.";

        /// <summary>Mensaje PhoneCodeRequested.</summary>
        public const string PhoneCodeRequested = "La solicitud del código de verificación fue procesada.";


        /// <summary>Ese correo ya tiene una cuenta. Inicia sesión o recupera tu contraseña.</summary>
        public const string EmailAlreadyRegistered = "Ese correo ya tiene una cuenta. Inicia sesión o recupera tu contraseña.";

        /// <summary>El correo o la contraseña no son correctos.</summary>
        public const string InvalidCredentials = "El correo o la contraseña no son correctos.";

        /// <summary>Confirma tu correo antes de iniciar sesión. Revisa tu bandeja de entrada o pide un código.</summary>
        public const string EmailUnconfirmed = "Confirma tu correo antes de iniciar sesión. Revisa tu bandeja de entrada o pide un código.";

        /// <summary>No pudimos enviar el código a tu celular. Usa tu aplicación o un código de recuperación.</summary>
        public const string PhoneBackupUnavailable = "No pudimos enviar el código a tu celular. Usa tu aplicación o un código de recuperación.";

        /// <summary>Esta cuenta está desactivada. Comunícate con soporte.</summary>
        public const string AccountInactive = "Esta cuenta está desactivada. Comunícate con soporte.";

        /// <summary>No tienes acceso a esa empresa.</summary>
        public const string CompanyAccessDenied = "No tienes acceso a esa empresa.";

        /// <summary>El código no es correcto. Escribe el que muestra ahora tu aplicación o usa un código de recuperación.</summary>
        public const string InvalidSecondFactor = "El código no es correcto. Escribe el que muestra ahora tu aplicación o usa un código de recuperación.";

        /// <summary>Tu sesión venció. Vuelve a iniciar sesión.</summary>
        public const string SessionExpired = "Tu sesión venció. Vuelve a iniciar sesión.";

        /// <summary>Tu sesión se cerró porque se inició sesión con tu cuenta en otro navegador o dispositivo. Si no fuiste tú, cambia tu contraseña.</summary>
        public const string SessionReplaced = "Tu sesión se cerró porque se inició sesión con tu cuenta en otro navegador o dispositivo. Si no fuiste tú, cambia tu contraseña.";

        /// <summary>Indica el tiempo de bloqueo de la cuenta.</summary>
        public static string AccountLocked(int minutes)
        {
            return $"Por seguridad bloqueamos el acceso tras varios intentos fallidos. Vuelve a intentarlo en {minutes} minutos o recupera tu contraseña.";
        }
    }
}