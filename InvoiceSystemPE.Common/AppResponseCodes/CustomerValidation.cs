namespace InvoiceSystemPE.Common;

public static partial class AppResponseCodes
{
    public static partial class Messages
    {
        /// <summary>Códigos de CustomerValidation.</summary>
        public static class CustomerValidation
        {
            /// <summary>Código InvalidRuc.</summary>
            public const string InvalidRuc = "CustomerValidation.InvalidRuc";

            /// <summary>Código RucLength.</summary>
            public const string RucLength = "CustomerValidation.RucLength";

            /// <summary>Código DniLength.</summary>
            public const string DniLength = "CustomerValidation.DniLength";

            /// <summary>Código DocumentCharacters.</summary>
            public const string DocumentCharacters = "CustomerValidation.DocumentCharacters";
        }
    }
}