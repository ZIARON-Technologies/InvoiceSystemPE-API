namespace InvoiceSystemPE.Common;

public static partial class AppResponseMessages
{
    /// <summary>Mensajes comunes para errores y datos inválidos.</summary>
    public static class Error
    {
        /// <summary>La ruta solicitada no existe.</summary>
        public const string RouteNotFound = "No encontramos la ruta solicitada.";

        /// <summary>La operación no acepta el método HTTP solicitado.</summary>
        public const string MethodNotAllowed = "El método solicitado no está permitido para esta ruta.";

        /// <summary>El valor recibido no puede convertirse o no cumple el formato esperado.</summary>
        public const string InvalidFieldValue = "El valor enviado no es válido o tiene un formato incorrecto.";

        /// <summary>No se pudo completar la operación.</summary>
        public const string Operation = "No se pudo completar la operación.";
        /// <summary>Hay errores de validación en uno o más campos.</summary>
        public const string InvalidData = "Revisa los datos marcados.";

        /// <summary>Mensaje de error para RequestTooLarge.</summary>
        public const string RequestTooLarge = "La solicitud supera el tamaño permitido.";

        /// <summary>Mensaje de error para UnexpectedError.</summary>
        public const string UnexpectedError = "Ocurrió un error inesperado. Comunícate con soporte indicando el código de seguimiento.";

        /// <summary>Mensaje de error para TooManyAttempts.</summary>
        public const string TooManyAttempts = "Demasiados intentos seguidos. Espera y vuelve a intentarlo.";

        /// <summary>Mensaje de error para TransferUnavailable.</summary>
        public const string TransferUnavailable = "La recepción de transferencias no está disponible o su límite no está configurado.";

        /// <summary>Mensaje de error para FormTooLarge.</summary>
        public const string FormTooLarge = "El formulario supera el tamaño permitido.";

        /// <summary>Mensaje de error para UploadLimitUnavailable.</summary>
        public const string UploadLimitUnavailable = "No se pudo verificar el límite de carga. Inténtalo más tarde.";

        /// <summary>Mensaje de error para CompanyChanged.</summary>
        public const string CompanyChanged = "Cambiaste de empresa en otra pestaña. Revisa los datos de la pantalla antes de continuar: no se guardó nada.";

        /// <summary>Mensaje de error para ChangeTemporaryCredential.</summary>
        public const string ChangeTemporaryCredential = "Cambia tu contraseña temporal para continuar.";

        /// <summary>Mensaje de error para PlatformPermissionDenied.</summary>
        public const string PlatformPermissionDenied = "No tienes permiso vigente para esta operación de plataforma.";

        /// <summary>Mensaje de error para ApiRequestLimit.</summary>
        public const string ApiRequestLimit = "La integración alcanzó el límite de solicitudes. Inténtalo más tarde.";

        /// <summary>Mensaje de error para CompanyRequired.</summary>
        public const string CompanyRequired = "Primero elige o registra una empresa.";

        /// <summary>Mensaje de error para SearchTextTooShort.</summary>
        public const string SearchTextTooShort = "Escriba al menos 3 caracteres para buscar.";

        /// <summary>Mensaje de error para VerificationExpired.</summary>
        public const string VerificationExpired = "La verificación venció o se agotaron los intentos. Vuelve a iniciar sesión.";
    }
}