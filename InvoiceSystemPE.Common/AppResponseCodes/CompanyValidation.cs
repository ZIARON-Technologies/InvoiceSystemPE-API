namespace InvoiceSystemPE.Common;

public static partial class AppResponseCodes
{
    public static partial class Messages
    {
        /// <summary>Códigos de la categoría CompanyValidation.</summary>
        public static class CompanyValidation
        {
            /// <summary>Código del mensaje InvalidRucChecksum.</summary>
            public const string InvalidRucChecksum = "CompanyValidation.InvalidRucChecksum";

            /// <summary>Código del mensaje InvalidRucLength.</summary>
            public const string InvalidRucLength = "CompanyValidation.InvalidRucLength";

            /// <summary>Código del mensaje UnregisteredUserNamesRequired.</summary>
            public const string UnregisteredUserNamesRequired = "CompanyValidation.UnregisteredUserNamesRequired";
        }
    }
}