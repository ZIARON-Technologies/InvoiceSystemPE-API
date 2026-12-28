namespace InvoiceSystemPE.Common;

public static partial class AppResponseCodes
{
    public static partial class Messages
    {
        /// <summary>Mensajes adicionales para operaciones comerciales.</summary>
        public static class AdditionalMessages
        {
            /// <summary>Mensaje MissingSunatCredentials.</summary>
            public const string MissingSunatCredentials = "AdditionalMessages.MissingSunatCredentials";

            /// <summary>Mensaje RetriesExhausted.</summary>
            public const string RetriesExhausted = "AdditionalMessages.RetriesExhausted";

            /// <summary>Mensaje TaxStatus.</summary>
            public const string TaxStatus = "AdditionalMessages.TaxStatus";

            /// <summary>Mensaje TaxCondition.</summary>
            public const string TaxCondition = "AdditionalMessages.TaxCondition";

            /// <summary>Mensaje RucWarning.</summary>
            public const string RucWarning = "AdditionalMessages.RucWarning";

            /// <summary>Mensaje CreditNoteExceeds.</summary>
            public const string CreditNoteExceeds = "AdditionalMessages.CreditNoteExceeds";

            /// <summary>Mensaje CreditNoteExceedsBalance.</summary>
            public const string CreditNoteExceedsBalance = "AdditionalMessages.CreditNoteExceedsBalance";
        }
    }
}