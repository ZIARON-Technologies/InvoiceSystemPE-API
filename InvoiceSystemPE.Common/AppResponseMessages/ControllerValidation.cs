namespace InvoiceSystemPE.Common;

public static partial class AppResponseMessages
{
    /// <summary>Mensajes de ControllerValidation.</summary>
    public static class ControllerValidation
    {
        /// <summary>Mensaje de contraseña incorrecta.</summary>
        public const string Message004 = "La contraseña no es correcta.";

        /// <summary>Mensaje Message001.</summary>
        public const string Message001 = "El código no es correcto. Escribe el que muestra ahora tu aplicación o usa un código de recuperación.";

        /// <summary>Mensaje Message002.</summary>
        public const string Message002 = "Selecciona la cuenta de destino de la transferencia.";

        /// <summary>Mensaje Message003.</summary>
        public const string Message003 = "No encontramos la empresa activa. Vuelve a elegirla.";
    }
}