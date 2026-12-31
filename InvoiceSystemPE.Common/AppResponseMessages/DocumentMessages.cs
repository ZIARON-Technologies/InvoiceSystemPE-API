namespace InvoiceSystemPE.Common;

public static partial class AppResponseMessages
{
    /// <summary>Mensajes DocumentMessages.</summary>
    public static class DocumentMessages
    {
        /// <summary>Mensaje Message001.</summary>
        public const string Message001 = "La clave de idempotencia ya corresponde a una solicitud diferente.";

        /// <summary>Mensaje Message002.</summary>
        public const string Message002 = "El comprobante se está enviando en este momento. Espera unos segundos.";

        /// <summary>Mensaje Message003.</summary>
        public const string Message003 = "SUNAT rechazó este comprobante: no se puede reenviar. Emite uno nuevo con los datos corregidos.";

        /// <summary>Mensaje Message004.</summary>
        public const string Message004 = "SUNAT ya recibió este comprobante: no hace falta reenviarlo.";

        /// <summary>Mensaje Message005.</summary>
        public const string Message005 = "Comprobante electrónico";
    }
}