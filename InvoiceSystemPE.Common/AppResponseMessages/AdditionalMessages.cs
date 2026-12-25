namespace InvoiceSystemPE.Common;

public static partial class AppResponseMessages
{
    /// <summary>Mensajes adicionales para operaciones comerciales.</summary>
    public static class AdditionalMessages
    {
        /// <summary>Mensaje MissingSunatCredentials.</summary>
        public const string MissingSunatCredentials = "Falta configurar el certificado digital y el usuario SOL de la empresa para enviar a SUNAT.";

        /// <summary>Mensaje RetriesExhausted.</summary>
        public const string RetriesExhausted = "{0} Se agotaron los reintentos automáticos: usa \"Reenviar\" cuando SUNAT esté disponible.";

        /// <summary>Mensaje TaxStatus.</summary>
        public const string TaxStatus = "estado {0}";

        /// <summary>Mensaje TaxCondition.</summary>
        public const string TaxCondition = "condición {0}";

        /// <summary>Mensaje RucWarning.</summary>
        public const string RucWarning = "Según SUNAT, este RUC está con {0}.";

        /// <summary>Mensaje CreditNoteExceeds.</summary>
        public const string CreditNoteExceeds = "La nota de crédito no puede superar el {0} ({1:0.00}) del comprobante que modifica.";
    }
}