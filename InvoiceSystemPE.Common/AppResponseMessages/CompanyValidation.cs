namespace InvoiceSystemPE.Common;

public static partial class AppResponseMessages
{
    /// <summary>Mensajes de validación de empresa y usuario.</summary>
    public static class CompanyValidation
    {
        /// <summary>El RUC no es válido: revisa los dígitos.</summary>
        public const string InvalidRucChecksum = "El RUC no es válido: revisa los dígitos.";

        /// <summary>El RUC debe tener 11 dígitos.</summary>
        public const string InvalidRucLength = "El RUC debe tener 11 dígitos.";

        /// <summary>Ese correo aún no tiene cuenta: escribe sus nombres.</summary>
        public const string UnregisteredUserNamesRequired = "Ese correo aún no tiene cuenta: escribe sus nombres.";
    }
}