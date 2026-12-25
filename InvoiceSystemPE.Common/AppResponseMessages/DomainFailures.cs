namespace InvoiceSystemPE.Common;

public static partial class AppResponseMessages
{
    /// <summary>Mensajes de DomainFailures.</summary>
    public static class DomainFailures
    {
        /// <summary>Mensaje InvalidPromotion.</summary>
        public const string InvalidPromotion = "La promoción o el período no son válidos.";

        /// <summary>Mensaje AmountOutOfRange.</summary>
        public const string AmountOutOfRange = "El importe debe estar entre 0 y 999 999 999 999.99.";
    }
}