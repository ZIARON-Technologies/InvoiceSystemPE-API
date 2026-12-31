namespace InvoiceSystemPE.Common;

public static partial class AppResponseMessages
{
    /// <summary>Mensajes AccessMessages.</summary>
    public static class AccessMessages
    {
        /// <summary>Mensaje Message001.</summary>
        public const string Message001 = "La API key no tiene un formato válido.";

        /// <summary>Mensaje Message002.</summary>
        public const string Message002 = "La API key no es válida o ya venció.";

        /// <summary>Mensaje Message003.</summary>
        public const string Message003 = "La API key debe estar limitada a una empresa.";

        /// <summary>Mensaje Message004.</summary>
        public const string Message004 = "La integración no está habilitada para la empresa o su ambiente actual.";

        /// <summary>Mensaje Message005.</summary>
        public const string Message005 = "La integración dejó de estar disponible.";

        /// <summary>Mensaje Message006.</summary>
        public const string Message006 = "Tu perfil no tiene permiso para hacer esto. Pídeselo al administrador de la empresa.";
    }
}