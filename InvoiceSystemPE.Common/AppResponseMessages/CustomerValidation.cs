namespace InvoiceSystemPE.Common;

public static partial class AppResponseMessages
{
    /// <summary>Mensajes de CustomerValidation.</summary>
    public static class CustomerValidation
    {
        /// <summary>Mensaje InvalidRuc.</summary>
        public const string InvalidRuc = "El RUC no es válido: revisa los dígitos.";

        /// <summary>Mensaje RucLength.</summary>
        public const string RucLength = "El RUC debe tener 11 dígitos.";

        /// <summary>Mensaje DniLength.</summary>
        public const string DniLength = "El DNI debe tener 8 dígitos.";

        /// <summary>Mensaje DocumentCharacters.</summary>
        public const string DocumentCharacters = "Escribe hasta 12 letras o números.";
    }
}