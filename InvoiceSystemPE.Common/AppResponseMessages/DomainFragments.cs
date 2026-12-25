namespace InvoiceSystemPE.Common;

public static partial class AppResponseMessages
{
    /// <summary>Mensajes de DomainFragments.</summary>
    public static class DomainFragments
    {
        /// <summary>Mensaje ReceiptSeries.</summary>
        public const string ReceiptSeries = "la de una boleta empieza con B y tiene 4 caracteres (por ejemplo B001)";

        /// <summary>Mensaje NoteSeries.</summary>
        public const string NoteSeries = "la de una nota empieza con F o B y tiene 4 caracteres (por ejemplo F001)";

        /// <summary>Mensaje InvoiceSeries.</summary>
        public const string InvoiceSeries = "la de una factura empieza con F y tiene 4 caracteres (por ejemplo F001)";
    }
}