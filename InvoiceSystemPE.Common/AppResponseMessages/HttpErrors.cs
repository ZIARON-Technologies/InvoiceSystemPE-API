namespace InvoiceSystemPE.Common;

public static partial class AppResponseMessages
{
    /// <summary>Mensajes de respuesta HTTP.</summary>
    public static class HttpErrors
    {
        /// <summary>Mensaje HTTP Message001.</summary>
        public const string Message001 = "Revisa los datos marcados.";

        /// <summary>Mensaje HTTP Message002.</summary>
        public const string Message002 = "Por seguridad bloqueamos el acceso tras varios intentos fallidos. Espera unos minutos o recupera tu contraseña.";

        /// <summary>Mensaje HTTP Message003.</summary>
        public const string Message003 = "La recepción de transferencias aún no está disponible.";

        /// <summary>Mensaje HTTP Message004.</summary>
        public const string Message004 = "Revisa el archivo y las condiciones de la orden.";

        /// <summary>Mensaje HTTP Message005.</summary>
        public const string Message005 = "Las condiciones de la orden no tienen un formato válido.";

        /// <summary>Mensaje HTTP Message006.</summary>
        public const string Message006 = "El archivo supera el tamaño permitido.";

        /// <summary>Mensaje HTTP Message007.</summary>
        public const string Message007 = "La solicitud no viene de la aplicación. Abre la aplicación desde su dirección y vuelve a intentarlo.";

        /// <summary>Mensaje HTTP Message008.</summary>
        public const string Message008 = "Por seguridad, confirma tu contraseña para continuar.";
    }
}