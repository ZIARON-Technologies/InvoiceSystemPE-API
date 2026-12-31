namespace InvoiceSystemPE.Common;

public static partial class AppResponseMessages
{
    /// <summary>Mensajes de SeriesLabels.</summary>
    public static class SeriesLabels
    {
        /// <summary>Formato de las series de guías.</summary>
        public const string GuideFormat = "La serie de una {0} tiene 4 caracteres y empieza con {1}. Ejemplo: {1}001.";

        /// <summary>Mensaje Message001.</summary>
        public const string Message001 = "Factura electrónica";

        /// <summary>Mensaje Message002.</summary>
        public const string Message002 = "Boleta electrónica";

        /// <summary>Mensaje Message003.</summary>
        public const string Message003 = "Nota de crédito electrónica";

        /// <summary>Mensaje Message004.</summary>
        public const string Message004 = "Nota de débito electrónica";

        /// <summary>Mensaje Message005.</summary>
        public const string Message005 = "Guía de remisión remitente electrónica";

        /// <summary>Mensaje Message006.</summary>
        public const string Message006 = "Guía de remisión transportista electrónica";

        /// <summary>Mensaje Message007.</summary>
        public const string Message007 = "guía de remisión remitente";

        /// <summary>Mensaje Message008.</summary>
        public const string Message008 = "guía de remisión transportista";

        /// <summary>Mensaje Message009.</summary>
        public const string Message009 = "La serie de una factura empieza con F. Ejemplo: F001.";

        /// <summary>Mensaje Message010.</summary>
        public const string Message010 = "La serie de una boleta empieza con B. Ejemplo: B001.";

        /// <summary>Mensaje Message011.</summary>
        public const string Message011 = "La serie de una nota empieza con F o B, según el documento que modifica. Ejemplo: F001.";
    }
}