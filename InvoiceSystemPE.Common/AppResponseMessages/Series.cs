namespace InvoiceSystemPE.Common;

public static partial class AppResponseMessages
{
    /// <summary>Mensajes de gestión de series.</summary>
    public static class Series
    {
        /// <summary>No encontramos la serie.</summary>
        public const string NotFound = "No encontramos la serie.";

        /// <summary>Elige el tipo de comprobante.</summary>
        public const string ChooseDocumentType = "Elige el tipo de comprobante.";

        /// <summary>Escribe un número entre 0 y 99999998 (0 si la serie es nueva).</summary>
        public const string InvalidLastNumber = "Escribe un número entre 0 y 99999998 (0 si la serie es nueva).";
    }
}