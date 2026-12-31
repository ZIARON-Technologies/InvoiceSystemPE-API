namespace InvoiceSystemPE.Common;

public static partial class AppResponseMessages
{
    /// <summary>Mensajes SupportMessages.</summary>
    public static class SupportMessages
    {
        /// <summary>Mensaje Message001.</summary>
        public const string Message001 = "Uso: support initialize-platform --user <public-id> --ticket <reference> --operator <identifier>";

        /// <summary>Mensaje Message002.</summary>
        public const string Message002 = "Administrador inicial de plataforma asignado. La operación quedó auditada.";

        /// <summary>Mensaje Message003.</summary>
        public const string Message003 = "Uso: support reset-access --email <email> --ticket <reference>";

        /// <summary>Mensaje Message004.</summary>
        public const string Message004 = "Acceso restablecido. Entrega esta contraseña temporal por un canal seguro (se pedirá cambiarla al entrar):";

        /// <summary>Mensaje Message005.</summary>
        public const string Message005 = "La verificación en dos pasos quedó desactivada: recomiéndale volver a activarla.";
    }
}