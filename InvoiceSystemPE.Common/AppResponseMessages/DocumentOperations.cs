namespace InvoiceSystemPE.Common;

public static partial class AppResponseMessages
{
    /// <summary>Mensajes de operaciones de comprobantes y guías.</summary>
    public static class DocumentOperations
    {
        /// <summary>Mensaje DocumentProcessed.</summary>
        public const string DocumentProcessed = "Operación del comprobante procesada. Revisa su estado en SUNAT.";

        /// <summary>Mensaje DocumentsListed.</summary>
        public const string DocumentsListed = "Comprobantes consultados correctamente.";

        /// <summary>Mensaje AdvancesListed.</summary>
        public const string AdvancesListed = "Anticipos consultados correctamente.";

        /// <summary>Mensaje DocumentRetrieved.</summary>
        public const string DocumentRetrieved = "Comprobante consultado correctamente.";

        /// <summary>Mensaje NotesListed.</summary>
        public const string NotesListed = "Notas del comprobante consultadas correctamente.";

        /// <summary>Mensaje ResendProcessed.</summary>
        public const string ResendProcessed = "Reenvío procesado. Revisa el estado del comprobante en SUNAT.";

        /// <summary>Mensaje CancellationRequested.</summary>
        public const string CancellationRequested = "Solicitud de anulación del comprobante registrada correctamente.";

        /// <summary>Mensaje GuideCreated.</summary>
        public const string GuideCreated = "Guía de remisión registrada correctamente.";

        /// <summary>Mensaje GuidesListed.</summary>
        public const string GuidesListed = "Guías de remisión consultadas correctamente.";

        /// <summary>Mensaje GuideRetrieved.</summary>
        public const string GuideRetrieved = "Guía de remisión consultada correctamente.";

        /// <summary>Mensaje GuideProcessed.</summary>
        public const string GuideProcessed = "Operación de la guía procesada. Revisa su estado en SUNAT.";

        /// <summary>Mensaje ShareLinkCreated.</summary>
        public const string ShareLinkCreated = "Enlace para compartir creado correctamente.";

        /// <summary>Mensaje EmailRequestProcessed.</summary>
        public const string EmailRequestProcessed = "Solicitud de envío por correo procesada.";

        /// <summary>Mensaje LastSaleQueried.</summary>
        public const string LastSaleQueried = "Última venta al cliente consultada correctamente.";

        /// <summary>Mensaje FrequentItemsListed.</summary>
        public const string FrequentItemsListed = "Ítems frecuentes consultados correctamente.";
    }
}