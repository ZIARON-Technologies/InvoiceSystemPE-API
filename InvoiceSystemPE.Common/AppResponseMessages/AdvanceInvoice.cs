namespace InvoiceSystemPE.Common;

public static partial class AppResponseMessages
{
    /// <summary>Mensajes de validación de facturas de anticipo.</summary>
    public static class AdvanceInvoice
    {
        /// <summary>El anticipo no pertenece a la empresa o no es una factura de anticipo.</summary>
        public const string Invalid = "Uno de los anticipos no es una factura de anticipo de esta empresa.";

        /// <summary>El anticipo todavía no está aceptado.</summary>
        public static string NotAccepted(string number)
        {
            return $"El anticipo {number} todavía no fue aceptado por SUNAT.";
        }

        /// <summary>El anticipo está en otra moneda.</summary>
        public static string DifferentCurrency(string number)
        {
            return $"El anticipo {number} está en otra moneda.";
        }

        /// <summary>El anticipo ya fue descontado.</summary>
        public static string AlreadyApplied(string number)
        {
            return $"El anticipo {number} ya se descontó en otra factura.";
        }
    }
}